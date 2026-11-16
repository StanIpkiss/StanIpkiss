using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les maisons et le mobilier faits dans Blender (voir Docs/Maisons.md), exportés par Commun/Scripts/export_unity.py dans
    // Modeles/Maisons/... et Modeles/Mobilier/... (un FBX par asset). À chaque import :
    //  - la première fois seulement (les réglages changés ensuite par Benjamin sont gardés) : pas d'animation, ni caméra ni lumière du FBX,
    //    normales importées (facettes plates), pas de collider ajouté, pas d'UV de lightmap générées (elles iraient dans UV1, libre) ;
    //  - matériaux : M_Ranch (shader Ranch/Personnalisable) sur la première partie de chaque maillage, M_Ranch_Verre sur la seconde (le verre) ;
    //  - les objets « UCX_... » deviennent des MeshCollider convexes (sans rendu) ;
    //  - les LOD (« _LOD0 », « _LOD1 », « _LOD2 ») : seuils d'écran réglés ;
    //  - les marqueurs « Lumiere_... » (propriétés lumiere_type / lumiere_energie / lumiere_angle) deviennent des Light chaudes.
    // Puis un prefab par FBX, au même chemin sous Prefabs/ (Modeles/Maisons/X/Y.fbx -> Prefabs/Maisons/X/Y.prefab), avec
    // CouleursPersonnalisables sur la racine : créé s'il manque, jamais écrasé (« Ranch > Outils > Refaire les prefabs... » le complète).
    public class ImportAssetsMaisons : AssetPostprocessor
    {
        static readonly string[] Dossiers = { "Assets/Ranch/Modeles/Maisons/", "Assets/Ranch/Modeles/Mobilier/" };
        const string DossierMateriaux = "Assets/Ranch/Genere/Materiaux/Personnalisable/";
        const string DossierTextures = "Assets/Ranch/Genere/Textures/Personnalisable/";
        static readonly float[] SeuilsLod = { 0.30f, 0.10f, 0.025f };   // part de la hauteur de l'écran où l'on passe au LOD suivant
        static readonly Color CouleurLumiere = new Color(1f, 0.74f, 0.45f);   // ~2700 K, comme dans Blender

        // à monter quand on change ce que fait l'import : Unity réimporte alors ces modèles et textures
        // (2 : lumières moins fortes ; 3 : fil du bois en pleine taille, trilinéaire, anisotrope)
        public override uint GetVersion() => 6;   // 4 : textures en 2D ; 6 : maillages imbriqués remis droits, verre en sous-maillage

        static bool EstModele(string chemin) =>
            Dossiers.Any(chemin.StartsWith) && chemin.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase);

        static string CheminPrefab(string modele) =>
            Path.ChangeExtension(modele.Replace("Assets/Ranch/Modeles/", "Assets/Ranch/Prefabs/"), ".prefab").Replace('\\', '/');

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(DossierTextures)) return;
            var t = (TextureImporter)assetImporter;
            bool palette = assetPath.Contains("Palette");
            // image 2D : avec un .meta incomplet, Unity les importait en cubemaps (le matériau ne pouvait pas s'en servir : murs unis)
            t.textureType = TextureImporterType.Default;
            t.textureShape = TextureImporterShape.Texture2D;
            t.sRGBTexture = palette;                 // le fil du bois est une donnée (« neutre » à 0,8), la palette une couleur
            // fil du bois : pleine taille (4096 : à 2048 les veines fines disparaissaient), trilinéaire et anisotrope (les murs se voient
            // de biais), compression haute qualité (le grain est peu contrasté : la compression ordinaire l'effaçait)
            t.filterMode = palette ? FilterMode.Point : FilterMode.Trilinear;
            t.anisoLevel = palette ? 0 : 8;
            t.maxTextureSize = palette ? 32 : 4096;
            t.mipmapEnabled = !palette;
            t.wrapMode = palette ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            t.textureCompression = palette ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ;
            t.isReadable = false;
        }

        void OnPreprocessModel()
        {
            if (!EstModele(assetPath)) return;
            var m = (ModelImporter)assetImporter;
            // toujours (pas seulement au 1er import) : sans eux le modèle est faux
            m.bakeAxisConversion = false;  // l'export de Blender convertit déjà les axes (avec « true », la racine prenait 90°)
            // matériaux lus dans le FBX pour garder un sous-maillage par matériau (avec « None », le verre était fusionné au bois : vitres
            // opaques) ; ils sont remplacés par M_Ranch / M_Ranch_Verre dans OnPostprocessModel
            m.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            m.materialLocation = ModelImporterMaterialLocation.InPrefab;
            if (!assetImporter.importSettingsMissing) return;
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = false;
            m.importCameras = false;
            m.importLights = false;
            m.importBlendShapes = false;
            m.importNormals = ModelImporterNormals.Import;
            m.addCollider = false;
            m.generateSecondaryUV = false;          // les zones sont dans UV2 et UV3 ; UV1 reste aux lightmaps
            m.meshCompression = ModelImporterMeshCompression.Off;   // les UV de zone doivent rester des entiers exacts
        }

        void OnPostprocessGameObjectWithUserProperties(GameObject go, string[] noms, object[] valeurs)
        {
            if (!EstModele(assetPath) || !go.name.StartsWith("Lumiere_")) return;
            string type = "POINT";
            float energie = 20f, angle = 120f;
            for (int i = 0; i < noms.Length; i++)
            {
                if (noms[i] == "lumiere_type") type = valeurs[i].ToString();
                else if (noms[i] == "lumiere_energie") energie = System.Convert.ToSingle(valeurs[i]);
                else if (noms[i] == "lumiere_angle") angle = System.Convert.ToSingle(valeurs[i]);
            }
            var l = go.AddComponent<Light>();
            l.type = type == "SPOT" ? LightType.Spot : LightType.Point;
            l.color = CouleurLumiere;
            // watts de Blender -> intensité Unity (à régler en jeu) ; /15 brûlait les murs à 1 m d'un lampadaire (vitrine, 2026-10-31)
            l.intensity = Mathf.Clamp(energie / 40f, 0.15f, 3f);
            l.range = 1.5f + Mathf.Sqrt(energie) * 0.7f;
            l.shadows = LightShadows.None;
            if (l.type == LightType.Spot)
            {
                l.spotAngle = angle;
                go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // la lampe de Blender éclaire vers le bas (-Y dans Unity)
            }
        }

        void OnPostprocessModel(GameObject racine)
        {
            if (!EstModele(assetPath)) return;
            var ranch = AssetDatabase.LoadAssetAtPath<Material>(DossierMateriaux + "M_Ranch.mat");
            var verre = AssetDatabase.LoadAssetAtPath<Material>(DossierMateriaux + "M_Ranch_Verre.mat");
            // Dans ces FBX, chaque maillage (LOD, collision) est posé sans transformation par rapport à son parent ; l'export de Blender
            // (« appliquer la transformation ») ajoute 90° à ceux qui sont imbriqués (couverture du lit, portes et tiroirs) : on la retire.
            foreach (var f in racine.GetComponentsInChildren<MeshFilter>(true))
                if (f.transform != racine.transform)
                {
                    f.transform.localPosition = Vector3.zero;
                    f.transform.localRotation = Quaternion.identity;
                    f.transform.localScale = Vector3.one;
                }
            foreach (var t in racine.GetComponentsInChildren<Transform>(true).ToList())
            {
                if (!t.name.StartsWith("UCX_")) continue;
                var filtre = t.GetComponent<MeshFilter>();
                if (!filtre) continue;
                var col = t.gameObject.AddComponent<MeshCollider>();
                col.sharedMesh = filtre.sharedMesh;
                col.convex = true;
                Object.DestroyImmediate(t.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(filtre);
            }
            foreach (var rendu in racine.GetComponentsInChildren<MeshRenderer>(true))
            {
                // par le nom du matériau du FBX (M_Ranch / M_Ranch_Verre), pas par l'ordre des sous-maillages
                var mats = rendu.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                    mats[i] = mats[i] && mats[i].name.Contains("Verre") ? verre : ranch;
                rendu.sharedMaterials = mats;
            }
            foreach (var groupe in racine.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = groupe.GetLODs();
                for (int i = 0; i < lods.Length && i < SeuilsLod.Length; i++) lods[i].screenRelativeTransitionHeight = SeuilsLod[i];
                groupe.SetLODs(lods);
            }
        }

        // Les textures du matériau M_Ranch, posées par code : le matériau chargé avant l'import des textures restait sans elles
        // (2026-10-31 : murs unis, sans fil du bois, alors que le .mat avait les bonnes références).
        public static void LierTextures()
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(DossierMateriaux + "M_Ranch.mat");
            if (!mat) return;
            bool change = false;
            foreach (var (prop, fichier) in new[] { ("_FilBois", "BoisFil.png"), ("_FilLisse", "BoisFilLisse.png"), ("_Palette", "PaletteDefaut.png") })
            {
                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(DossierTextures + fichier);
                if (tex && mat.GetTexture(prop) != tex) { mat.SetTexture(prop, tex); change = true; }
            }
            if (change) { EditorUtility.SetDirty(mat); AssetDatabase.SaveAssetIfDirty(mat); }
        }

        static void OnPostprocessAllAssets(string[] importes, string[] supprimes, string[] deplaces, string[] anciens)
        {
            if (importes.Any(c => c.StartsWith(DossierTextures) || c.StartsWith(DossierMateriaux) || EstModele(c)))
                EditorApplication.delayCall += LierTextures;
            var modeles = importes.Where(EstModele).ToList();
            if (modeles.Count == 0) return;
            EditorApplication.delayCall += () => CreerPrefabs(modeles, false);
        }

        [OutilRanch("Ranch/Outils/Refaire les prefabs des maisons et du mobilier (manquants)")]
        public static void CreerPrefabsManquants()
        {
            var modeles = Dossiers.SelectMany(d => AssetDatabase.FindAssets("t:Model", new[] { d.TrimEnd('/') }))
                                  .Select(AssetDatabase.GUIDToAssetPath).Where(EstModele).Distinct().ToList();
            CreerPrefabs(modeles, true);
        }

        static void CreerPrefabs(List<string> modeles, bool bilan)
        {
            int crees = 0, completes = 0;
            foreach (var chemin in modeles)
            {
                string cible = CheminPrefab(chemin);
                if (File.Exists(cible))
                {
                    // jamais écrasé (Benjamin règle ses prefabs) : on ajoute seulement ce qui manque (porte, fenêtre)
                    if (!BesoinMecanisme(Path.GetFileNameWithoutExtension(cible), out var type) ||
                        AssetDatabase.LoadAssetAtPath<GameObject>(cible).GetComponent(type)) continue;
                    var contenu = PrefabUtility.LoadPrefabContents(cible);
                    AjouterMecanisme(contenu);
                    PrefabUtility.SaveAsPrefabAsset(contenu, cible);
                    PrefabUtility.UnloadPrefabContents(contenu);
                    completes++;
                    continue;
                }
                var modele = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (!modele) continue;
                CreerDossiers(Path.GetDirectoryName(cible).Replace('\\', '/'));
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(modele);
                instance.AddComponent<CouleursPersonnalisables>();
                AjouterMecanisme(instance);
                PrefabUtility.SaveAsPrefabAsset(instance, cible);   // variante du modèle : un nouvel export met le prefab à jour
                Object.DestroyImmediate(instance);
                crees++;
            }
            if (crees + completes > 0 || bilan)
                Debug.Log($"Maisons et mobilier : {crees} prefab(s) créé(s), {completes} complété(s) (porte, fenêtre) sur {modeles.Count} modèle(s).");
        }

        // Ce qui s'ouvre avec [E] : les portes (vantaux) et le châssis bas des fenêtres à guillotine.
        static bool BesoinMecanisme(string nom, out System.Type type)
        {
            type = nom.StartsWith("Porte_") ? typeof(PorteMaison) : nom == "Fenetre_Chassis_Bas" ? typeof(FenetreGuillotine) : null;
            return type != null;
        }

        static void AjouterMecanisme(GameObject racine)
        {
            if (!BesoinMecanisme(racine.name, out var type) || racine.GetComponent(type)) return;
            var c = racine.AddComponent(type);
            if (c is PorteMaison && racine.name == "Porte_Interieure")
            {
                // la porte intérieure s'ouvre dans l'autre sens (vers la pièce de droite, comme dans Blender)
                var so = new SerializedObject(c);
                so.FindProperty("angleOuvert").floatValue = 90f;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Dans les maisons montées, les portes posées ouvertes pour l'aperçu de Blender sont remises fermées (comme leur mur) :
        // PorteMaison prend la rotation de départ pour « fermée ».
        public static void FermerPortesDesMaisons()
        {
            foreach (var chemin in new[] { "Assets/Ranch/Prefabs/Maisons/Montees/PetiteMaison.prefab", "Assets/Ranch/Prefabs/Maisons/Montees/GrandeMaison.prefab" })
            {
                if (!File.Exists(chemin)) continue;
                var contenu = PrefabUtility.LoadPrefabContents(chemin);
                var enfants = contenu.transform.Cast<Transform>().ToList();
                var murs = enfants.Where(t => t.name.Contains("Porte_") && (t.name.StartsWith("Mur") || t.name.StartsWith("Cloison"))).ToList();
                int faites = 0;
                foreach (var porte in enfants.Where(t => t.name.StartsWith("Porte_")))
                {
                    var mur = murs.OrderBy(m => Vector3.Distance(m.localPosition, porte.localPosition)).FirstOrDefault();
                    if (!mur || Quaternion.Angle(mur.localRotation, porte.localRotation) < 0.5f) continue;
                    porte.localRotation = mur.localRotation;
                    faites++;
                }
                // fenêtres posées ouvertes (châssis bas monté de sa course) : redescendues au niveau des autres
                var chassis = enfants.Where(t => t.name.StartsWith("Fenetre_Chassis_Bas")).ToList();
                if (chassis.Count > 0)
                {
                    float bas = chassis.Min(t => t.localPosition.y);
                    foreach (var t in chassis.Where(t => t.localPosition.y > bas + 0.2f))
                    {
                        var g = t.GetComponent<FenetreGuillotine>();
                        float course = g ? new SerializedObject(g).FindProperty("course").floatValue : 0.481f;
                        t.localPosition -= Vector3.up * course;
                        faites++;
                    }
                }
                if (faites > 0) PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
                PrefabUtility.UnloadPrefabContents(contenu);
                Debug.Log($"{Path.GetFileName(chemin)} : {faites} porte(s) / fenêtre(s) remise(s) fermée(s).");
            }
        }

        static void CreerDossiers(string dossier)
        {
            if (AssetDatabase.IsValidFolder(dossier)) return;
            string parent = Path.GetDirectoryName(dossier).Replace('\\', '/');
            CreerDossiers(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(dossier));
        }
    }
}

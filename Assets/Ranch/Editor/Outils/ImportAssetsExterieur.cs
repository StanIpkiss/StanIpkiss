using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les assets d'extérieur faits dans Blender (voir Docs/Exterieur.md), exportés par City/Scripts/exporter_exterieur.py dans Modeles/Exterieur/<famille>/.
    // Comme les maisons (ImportAssetsMaisons), mais avec leurs propres matériaux : à chaque import, les réglages de première fois du modèle, puis les
    // matériaux et un prefab par modèle sous Prefabs/Exterieur/ : créés s'ils manquent, jamais écrasés (Benjamin règle ses prefabs et ses matériaux).
    //   Pierres : Ranch/Pierre, collider convexe.          Cactus : Ranch/CouleurSommets, LOD, capsule.
    //   Arbres  : Ranch/Sapin, un prefab par saison ; l'hiver porte sa couche de neige (Neige_<arbre>), capsule sur le tronc.
    //   Herbe   : le matériau Herbe3D du terrain, sans ombres ni collider.
    // Rien n'est posé dans les scènes.
    public class ImportAssetsExterieur : AssetPostprocessor
    {
        const string DossierModeles = "Assets/Ranch/Modeles/Exterieur/";
        const string DossierPrefabs = "Assets/Ranch/Prefabs/Exterieur/";
        const string DossierMateriaux = "Assets/Ranch/Genere/Materiaux/Exterieur/";
        const string DossierTextures = "Assets/Ranch/Genere/Textures/Exterieur/";
        const string MateriauHerbe = "Assets/Ranch/Genere/Materiaux/Herbe3D.mat";
        static readonly float[] SeuilsLod = { 0.30f, 0.10f, 0.012f };   // visible plus loin que les maisons : le décor se voit de loin

        // (saison, couleur des aiguilles, mode du shader) : mêmes couleurs que City/Scripts/arbres.py
        static readonly (string nom, string aiguilles, float mode)[] Saisons =
        {
            ("Printemps", "#6E9A4E", 0f), ("Ete", "#467A44", 0f), ("Automne", "#B9702F", 1f), ("Hiver", "#4C686A", 2f),
        };

        public override uint GetVersion() => 1;

        static bool EstModele(string chemin) => chemin.StartsWith(DossierModeles) && chemin.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(DossierTextures)) return;
            var t = (TextureImporter)assetImporter;
            string nom = Path.GetFileNameWithoutExtension(assetPath);
            t.textureShape = TextureImporterShape.Texture2D;
            t.anisoLevel = 4;
            t.filterMode = FilterMode.Trilinear;
            t.mipmapEnabled = true;
            t.isReadable = false;
            if (nom.StartsWith("Sol"))
            {
                bool relief = nom.EndsWith("Relief"), masque = nom.EndsWith("Masque");
                t.textureType = relief ? TextureImporterType.NormalMap : TextureImporterType.Default;
                t.sRGBTexture = !relief && !masque;
                t.wrapMode = TextureWrapMode.Repeat;
                // Neige et asphalte se voient surtout de loin : 1024 px suffisent (2026-11-08, ~10 Mo de mémoire graphique en moins)
                // les masques (la hauteur, pour la neige et le mélange) aussi : 1024 px suffisent (2026-11-08)
                t.maxTextureSize = nom.StartsWith("SolNeige") || nom.StartsWith("SolAsphalte") || masque ? 1024 : 2048;
            }
            else if (nom == "PierreRelief")
            {
                t.textureType = TextureImporterType.NormalMap;
                t.wrapMode = TextureWrapMode.Repeat;
            }
            else if (nom == "PierreGrain")
            {
                t.textureType = TextureImporterType.Default;
                t.sRGBTexture = false;               // une donnée (« neutre » à 0,8), pas une couleur
                t.wrapMode = TextureWrapMode.Repeat;
            }
            else
            {
                t.textureType = TextureImporterType.Default;
                t.sRGBTexture = true;                // comme dans Blender : les seuils du shader sont réglés sur ces valeurs
                t.alphaIsTransparency = true;
                t.mipMapsPreserveCoverage = true;    // sinon les branches maigrissent et disparaissent au loin
                t.alphaTestReferenceValue = 0.5f;
                t.wrapMode = TextureWrapMode.Clamp;
                t.maxTextureSize = 2048;
            }
        }

        void OnPreprocessModel()
        {
            if (!EstModele(assetPath)) return;
            var m = (ModelImporter)assetImporter;
            // toujours : sans eux le modèle est faux
            m.bakeAxisConversion = false;
            m.materialImportMode = ModelImporterMaterialImportMode.None;   // les matériaux sont posés sur les prefabs
            bool pierre = assetPath.StartsWith(DossierModeles + "Pierres/");
            m.importTangents = pierre ? ModelImporterTangents.CalculateMikk : ModelImporterTangents.None;   // le relief des pierres en a besoin
            if (!assetImporter.importSettingsMissing) return;
            m.animationType = ModelImporterAnimationType.None;
            m.importAnimation = false;
            m.importCameras = false;
            m.importLights = false;
            m.importBlendShapes = false;
            m.importNormals = ModelImporterNormals.Import;
            m.addCollider = false;
            m.generateSecondaryUV = false;
            m.meshCompression = ModelImporterMeshCompression.Off;
            m.isReadable = pierre;                  // le collider convexe des pierres
        }

        void OnPostprocessModel(GameObject racine)
        {
            if (!EstModele(assetPath)) return;
            // Comme les maisons : les maillages sont posés sans transformation sous leur parent ; l'export de Blender ajoute 90° à ceux qui sont imbriqués.
            foreach (var f in racine.GetComponentsInChildren<MeshFilter>(true))
                if (f.transform != racine.transform)
                {
                    f.transform.localPosition = Vector3.zero;
                    f.transform.localRotation = Quaternion.identity;
                    f.transform.localScale = Vector3.one;
                }
            foreach (var groupe in racine.GetComponentsInChildren<LODGroup>(true))
            {
                var lods = groupe.GetLODs();
                for (int i = 0; i < lods.Length && i < SeuilsLod.Length; i++) lods[i].screenRelativeTransitionHeight = SeuilsLod[i];
                groupe.SetLODs(lods);
            }
        }

        static void OnPostprocessAllAssets(string[] importes, string[] supprimes, string[] deplaces, string[] anciens)
        {
            if (importes.Any(EstModele)) EditorApplication.delayCall += () => Preparer(false);
        }

        [OutilRanch("Ranch/Outils/Refaire les prefabs de l'extérieur (manquants)")]
        public static void RefairePrefabs() => Preparer(true);

        static void Preparer(bool bilan)
        {
            var modeles = AssetDatabase.FindAssets("t:Model", new[] { DossierModeles.TrimEnd('/') })
                                       .Select(AssetDatabase.GUIDToAssetPath).Where(EstModele).Distinct().ToList();
            // à chaque passage, même si les prefabs existent : un matériau créé avant l'import des textures restait sans elles
            MateriauRoche();
            MateriauNeige();
            MateriauNeigeSaisons();
            MateriauSapinSaisons();
            MateriauHerbeSaisons();
            foreach (var saison in Saisons) MateriauSapin(saison.nom);
            int crees = 0;
            foreach (var chemin in modeles)
            {
                string relatif = chemin.Substring(DossierModeles.Length);
                string famille = relatif.Split('/')[0];
                string nom = Path.GetFileNameWithoutExtension(chemin);
                var modele = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (!modele) continue;
                switch (famille)
                {
                    case "Pierres":
                        crees += Prefab($"Pierres/{nom}", modele, i => HabillerPierre(i));
                        Completer($"{DossierPrefabs}Pierres/{nom}.prefab", MateriauRoche(), null, true);
                        break;
                    case "Cactus":
                        crees += Prefab($"Cactus/{nom}", modele, i => HabillerCactus(i));
                        break;
                    case "Arbres":
                        if (nom.StartsWith("Neige_")) break;     // pas de prefab à part : elle va sur l'arbre d'hiver
                        foreach (var saison in Saisons)
                        {
                            crees += Prefab($"Arbres/{nom}_{saison.nom}", modele, i => HabillerArbre(i, nom, saison.nom));
                            Completer($"{DossierPrefabs}Arbres/{nom}_{saison.nom}.prefab", MateriauSapin(saison.nom), MateriauNeige(), false);
                        }
                        crees += Prefab($"Arbres/{nom}", modele, i => HabillerArbre(i, nom, null));   // celui qui suit la saison
                        Completer($"{DossierPrefabs}Arbres/{nom}.prefab", MateriauSapinSaisons(), MateriauNeigeSaisons(), false);
                        break;
                    case "Herbe":
                        crees += Prefab($"Herbe/{nom}", modele, i => HabillerHerbe(i, nom));
                        break;
                }
            }
            AssetDatabase.SaveAssets();             // sinon les textures posées sur les matériaux restent en mémoire
            int avecLod = modeles.Count(c => AssetDatabase.LoadAssetAtPath<GameObject>(c)?.GetComponent<LODGroup>());
            var sansMateriau = AssetDatabase.FindAssets("t:Prefab", new[] { DossierPrefabs.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(c => AssetDatabase.LoadAssetAtPath<GameObject>(c).GetComponentsInChildren<MeshRenderer>(true).Any(r => !r.sharedMaterial || r.sharedMaterial.name.StartsWith("Default"))).ToList();
            if (crees > 0 || bilan)
                Debug.Log($"Extérieur : {crees} prefab(s) créé(s) sur {modeles.Count} modèle(s), {avecLod} avec LOD, {sansMateriau.Count} prefab(s) avec un maillage sans matériau {string.Join(", ", sansMateriau.Take(3))}.");
        }

        static int Prefab(string nom, GameObject modele, Action<GameObject> habiller)
        {
            string cible = $"{DossierPrefabs}{nom}.prefab";
            if (File.Exists(cible)) return 0;       // jamais écrasé
            CreerDossiers(Path.GetDirectoryName(cible).Replace('\\', '/'));
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(modele);
            habiller(instance);
            PrefabUtility.SaveAsPrefabAsset(instance, cible);
            UnityEngine.Object.DestroyImmediate(instance);
            return 1;
        }

        static void PoserMateriau(GameObject racine, Material m)
        {
            foreach (var r in racine.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = m;
        }

        static Bounds Boite(GameObject racine)
        {
            var rendus = racine.GetComponentsInChildren<MeshRenderer>(true);
            var b = rendus[0].bounds;
            foreach (var r in rendus) b.Encapsulate(r.bounds);
            return b;
        }

        static void HabillerPierre(GameObject racine)
        {
            PoserMateriau(racine, MateriauRoche());
            AjouterColliderPierre(racine);
        }

        // Sur la racine, avec le maillage le plus simple : le collider ne dépend pas du niveau affiché.
        static void AjouterColliderPierre(GameObject racine)
        {
            var filtres = racine.GetComponentsInChildren<MeshFilter>(true);
            var simple = filtres.OrderBy(f => f.sharedMesh ? f.sharedMesh.vertexCount : int.MaxValue).First();
            var c = racine.AddComponent<MeshCollider>();
            c.sharedMesh = simple.sharedMesh;
            c.convex = true;
        }

        // Un prefab existant dont le modèle a gagné des LOD : il garde son identité et ce qui y a été réglé ; on complète seulement ce qui manque
        // (les nouveaux maillages sont sans matériau, le collider posé sur l'ancien maillage est parti avec lui).
        static void Completer(string chemin, Material materiau, Material materiauNeige, bool collider)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (!prefab) return;
            bool SansMateriau(MeshRenderer r) => !r.sharedMaterial || r.sharedMaterial.name.StartsWith("Default") || r.sharedMaterial.name == "Lit";
            bool aFaire = prefab.GetComponentsInChildren<MeshRenderer>(true).Any(SansMateriau) || (collider && !prefab.GetComponentInChildren<MeshCollider>(true));
            if (!aFaire) return;
            var contenu = PrefabUtility.LoadPrefabContents(chemin);
            foreach (var r in contenu.GetComponentsInChildren<MeshRenderer>(true))
                if (SansMateriau(r)) r.sharedMaterial = r.name.StartsWith("Neige_") ? materiauNeige : materiau;
            if (collider && !contenu.GetComponentInChildren<MeshCollider>(true)) AjouterColliderPierre(contenu);
            PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
            PrefabUtility.UnloadPrefabContents(contenu);
        }

        static void HabillerCactus(GameObject racine)
        {
            PoserMateriau(racine, Materiau("M_Cactus", "Ranch/CouleurSommets", m => m.SetFloat("_Lissage", 0.05f)));
            var c = racine.AddComponent<CapsuleCollider>();
            float h = Boite(racine).size.y;
            c.height = h;
            c.radius = h * 0.075f;
            c.center = new Vector3(0f, h * 0.5f, 0f);
        }

        static void HabillerArbre(GameObject racine, string nom, string saison)
        {
            PoserMateriau(racine, saison == null ? MateriauSapinSaisons() : MateriauSapin(saison));
            float h = Boite(racine).size.y;
            var c = racine.AddComponent<CapsuleCollider>();
            c.height = h * 0.6f;
            c.radius = h * 0.035f;                  // le tronc : on passe sous les branches
            c.center = new Vector3(0f, h * 0.3f, 0f);
            if (saison != "Hiver" && saison != null) return;
            var neige = AssetDatabase.LoadAssetAtPath<GameObject>($"{DossierModeles}Arbres/Neige_{nom}.fbx");
            if (!neige)
            {
                Debug.LogWarning($"Extérieur : Neige_{nom}.fbx manque, {nom}_Hiver est sans sa couche de neige.");
                return;
            }
            var couche = (GameObject)PrefabUtility.InstantiatePrefab(neige, racine.transform);
            PoserMateriau(couche, saison == null ? MateriauNeigeSaisons() : MateriauNeige());
        }

        static void HabillerHerbe(GameObject racine, string nom)
        {
            // sans suffixe de saison : le maillage qui porte ses 4 saisons (Herbe_Courte_Rase, _Moyenne, _Pleine)
            bool saisons = nom is "Herbe_Courte_Rase" or "Herbe_Courte_Moyenne" or "Herbe_Courte_Pleine" or "Herbe_LOD1_Saisons" or "Herbe_LOD2_Saisons";
            PoserMateriau(racine, saisons ? MateriauHerbeSaisons() : AssetDatabase.LoadAssetAtPath<Material>(MateriauHerbe));
            foreach (var r in racine.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // Le matériau de l'herbe du terrain, qui suit la saison. Ses valeurs (saisons, vent commun) ne sont posées qu'à sa CRÉATION :
        // ensuite elles sont à Benjamin (audit du 2026-11-17 : _VentCommun était remis à 1 à chaque import de FBX et passe de nature).
        public static Material MateriauHerbeSaisons()
        {
            string chemin = $"{DossierMateriaux}M_Herbe_Saisons.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (!m)
            {
                CreerDossiers(DossierMateriaux.TrimEnd('/'));
                m = new Material(AssetDatabase.LoadAssetAtPath<Material>(MateriauHerbe));
                m.SetFloat("_AvecSaisons", 1f);
                m.SetFloat("_VentCommun", 1f);    // le script Vent de la carte
                AssetDatabase.CreateAsset(m, chemin);
            }
            return m;
        }

        // Les feuilles d'automne : quelques losanges facettés qui tombent en tournant, autour de la couronne d'un arbre (échelle : un arbre de 8 m).
        // Créé s'il manque, jamais écrasé. Le mouvement est réglé ici au premier passage, ensuite sur le prefab.
        public static GameObject PrefabFeuilles()
        {
            string cible = $"{DossierPrefabs}Particules/FeuillesAutomne.prefab";
            var existant = AssetDatabase.LoadAssetAtPath<GameObject>(cible);
            if (existant) return existant;
            CreerDossiers(DossierMateriaux.TrimEnd('/'));
            CreerDossiers($"{DossierPrefabs}Particules");

            string cheminMesh = $"{DossierMateriaux}Feuille.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(cheminMesh);
            if (!mesh)
            {
                mesh = new Mesh { name = "Feuille" };
                mesh.SetVertices(new[] { new Vector3(0f, 0.5f, 0f), new Vector3(0.24f, 0.05f, 0f), new Vector3(0f, -0.5f, 0f), new Vector3(-0.24f, 0.05f, 0f) });
                mesh.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
                mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, cheminMesh);
            }
            var materiau = Materiau("M_Feuille", "Universal Render Pipeline/Particles/Lit", m => m.SetFloat("_Cull", 0f));

            var go = new GameObject("FeuillesAutomne");
            go.transform.localPosition = new Vector3(0f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var principal = ps.main;
            principal.playOnAwake = false;
            principal.loop = true;
            principal.maxParticles = 50;
            principal.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7f);
            principal.startSpeed = 0f;
            principal.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            principal.startRotation3D = true;
            principal.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            principal.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            principal.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            principal.startColor = new ParticleSystem.MinMaxGradient(Hex("#D06E2C"), Hex("#80401C"));
            principal.simulationSpace = ParticleSystemSimulationSpace.World;
            principal.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var emission = ps.emission;
            emission.rateOverTime = 5f;
            var forme = ps.shape;
            forme.shapeType = ParticleSystemShapeType.Box;
            forme.position = new Vector3(0f, 5.2f, 0f);
            forme.scale = new Vector3(4.5f, 4f, 4.5f);
            var vitesse = ps.velocityOverLifetime;
            vitesse.enabled = true;
            vitesse.space = ParticleSystemSimulationSpace.World;
            vitesse.x = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            vitesse.y = new ParticleSystem.MinMaxCurve(-0.75f, -0.5f);
            vitesse.z = new ParticleSystem.MinMaxCurve(0f, 0.15f);
            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.separateAxes = true;
            rotation.x = new ParticleSystem.MinMaxCurve(-3f, 3f);
            rotation.y = new ParticleSystem.MinMaxCurve(-3f, 3f);
            rotation.z = new ParticleSystem.MinMaxCurve(-3f, 3f);
            var bruit = ps.noise;
            bruit.enabled = true;
            bruit.strength = 0.35f;
            bruit.frequency = 0.5f;
            var taille = ps.sizeOverLifetime;           // disparaît en douceur au lieu de traverser le sol
            taille.enabled = true;
            taille.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.85f, 1f), new Keyframe(1f, 0f)));
            var rendu = go.GetComponent<ParticleSystemRenderer>();
            rendu.renderMode = ParticleSystemRenderMode.Mesh;
            rendu.mesh = mesh;
            rendu.sharedMaterial = materiau;
            rendu.alignment = ParticleSystemRenderSpace.Local;
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<ParticulesSaison>();
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, cible);
            UnityEngine.Object.DestroyImmediate(go);
            return prefab;
        }

        static Texture2D Texture(string nom) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{DossierTextures}{nom}.png");

        static Color Hex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Color.magenta;

        // Créé s'il manque ; les valeurs réglées ensuite dans l'inspecteur sont gardées. Les textures sont reposées si elles manquent
        // (matériau créé avant l'import des textures).
        static Material Materiau(string nom, string shader, Action<Material> reglages = null)
        {
            string chemin = $"{DossierMateriaux}{nom}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(chemin);
            if (m) return m;
            CreerDossiers(DossierMateriaux.TrimEnd('/'));
            var s = Shader.Find(shader);
            if (!s)
            {
                Debug.LogError($"Extérieur : shader {shader} introuvable.");
                return null;
            }
            m = new Material(s) { enableInstancing = true };
            reglages?.Invoke(m);
            AssetDatabase.CreateAsset(m, chemin);
            return m;
        }

        // La texture n'est posée que si l'emplacement est VIDE (matériau neuf, ou créé avant l'import des textures) : une texture choisie
        // par Benjamin n'est plus remplacée à chaque import (audit du 2026-11-17).
        static void Lier(Material m, string propriete, string texture)
        {
            var t = Texture(texture);
            if (!m || !t || m.GetTexture(propriete)) return;
            m.SetTexture(propriete, t);
            EditorUtility.SetDirty(m);
        }

        static Material MateriauRoche()
        {
            var m = Materiau("M_Roche", "Ranch/Pierre");
            Lier(m, "_Grain", "PierreGrain");
            Lier(m, "_Relief", "PierreRelief");
            return m;
        }

        static Material MateriauSapin(string saison)
        {
            var s = Saisons.First(x => x.nom == saison);
            var mat = Materiau($"M_Sapin_{saison}", "Ranch/Sapin", m =>
            {
                m.SetColor("_Aiguilles", Hex(s.aiguilles));
                m.SetColor("_Ecorce", Hex("#7A6A58"));
                m.SetFloat("_Mode", s.mode);
                m.SetColor("_Nuance0", Hex("#5C3019"));
                m.SetColor("_Nuance1", Hex("#80401C"));
                m.SetColor("_Nuance2", Hex("#A85222"));
                m.SetColor("_Nuance3", Hex("#D06E2C"));
                m.SetColor("_Neige", Hex("#DDE3E8"));
                m.SetColor("_NeigeOmbre", Hex("#C3CED7"));
            });
            Lier(mat, "_Masque", "SapinMasque");
            return mat;
        }

        static Material MateriauSapinSaisons()
        {
            var mat = Materiau("M_Sapin_Saisons", "Ranch/Sapin", m =>
            {
                m.SetFloat("_Mode", 4f);
                m.SetColor("_AiguillesPrintemps", Hex("#6E9A4E"));
                m.SetColor("_Aiguilles", Hex("#467A44"));
                m.SetColor("_AiguillesHiver", Hex("#4C686A"));
                m.SetColor("_Ecorce", Hex("#7A6A58"));
                m.SetColor("_Nuance0", Hex("#5C3019"));
                m.SetColor("_Nuance1", Hex("#80401C"));
                m.SetColor("_Nuance2", Hex("#A85222"));
                m.SetColor("_Nuance3", Hex("#D06E2C"));
                m.SetColor("_Neige", Hex("#DDE3E8"));
                m.SetColor("_NeigeOmbre", Hex("#C3CED7"));
            });
            Lier(mat, "_Masque", "SapinMasque");
            return mat;
        }

        static Material MateriauNeigeSaisons()
        {
            var mat = Materiau("M_Sapin_Neige_Saisons", "Ranch/Sapin", m =>
            {
                m.SetFloat("_Mode", 3f);
                m.SetFloat("_SuitSaison", 1f);
            });
            Lier(mat, "_Masque", "SapinMasque");
            return mat;
        }

        static Material MateriauNeige()
        {
            var mat = Materiau("M_Sapin_Neige", "Ranch/Sapin", m => m.SetFloat("_Mode", 3f));
            Lier(mat, "_Masque", "SapinMasque");
            return mat;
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

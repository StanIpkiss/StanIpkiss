using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // Les assets d'extérieur dans la carte principale (Docs/Exterieur.md, 2026-11-06) : chaque sapin, rocher et cactus de l'ancien décor (Decor/…) est remplacé SUR PLACE
    // par un des nouveaux : même position, même rotation, même parent, même nom (les passes de la carte les reconnaissent à leur nom), caché s'il l'était.
    // L'herbe : le terrain ne la dessine plus, HerbeDessinee le fait, sur les mêmes données. S'ajoutent les objets Saison (et NeigeSapins) et Vent.
    // Sans effet sur ce qui est déjà passé : on peut la rejouer après une passe qui a replanté de l'ancien décor (le générateur et « Refaire les montagnes » l'appellent).
    // Les arbres ronds deviennent des sapins (Benjamin, 2026-11-06 : tout changer). L'armoise et les buissons restent : pas encore de modèle.
    public static partial class ConstructeurScene
    {
        const string PrefabsExterieur = "Assets/Ranch/Prefabs/Exterieur/";
        const string ModelesExterieur = "Assets/Ranch/Modeles/Exterieur/";
        const string CheminPrefabHerbeDessinee = PrefabsExterieur + "Herbe/HerbeDessinee.prefab";

        // Hauteur de l'ancien sapin : 8,9 m pour le grand sapin de 8,2 m. Largeur de l'ancien rocher, hauteur de l'ancien cactus : les nouveaux prennent leur place.
        const float AgrandissementSapins = 1.09f, LargeurAncienRocher = 1.85f, HauteurAncienCactus = 3.6f;
        const float EnfoncementPierres = 0.06f;     // part de sa hauteur : une pierre à fond plat ne flotte pas sur une pente

        static readonly (string nom, float part)[] SapinsCarte =
        {
            ("Sapin_Dense_Grand", 0.45f), ("Sapin_Ouvert_Grand", 0.25f), ("Sapin_Dense_Petit", 0.2f), ("Sapin_Ouvert_Petit", 0.1f),
        };
        static readonly (string nom, float part)[] RochersCarte =
        {
            ("Rocher_Rond", 1f), ("Rocher_Pointu", 1f), ("Rocher_Strates", 1f), ("Rocher_GrosRond", 1f),
            ("Rocher_Amas", 1f), ("Rocher_GrandBanc", 1f), ("Rocher_GrisDalles", 1f), ("Rocher_GrisBloc", 1f),
        };
        static readonly (string nom, float part)[] RochersDesertCarte = { ("Rocher_DesertPile", 1f), ("Rocher_DesertPlateau", 1f) };

        class Remplacement
        {
            public GameObject[] modeles;
            public float[] parts;
            public Func<GameObject, float> facteur;
            public float enfoncement;
        }

        [OutilRanch("Ranch/Carte/Nature : les nouveaux assets dans la carte principale")]
        internal static void MigrerNature()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Nature : à lancer hors du mode Play.");
                return;
            }
            if (!File.Exists(CheminCartePrincipale))
            {
                Debug.LogWarning($"Nature : {CheminCartePrincipale} n'existe pas.");
                return;
            }
            var scene = SceneManager.GetSceneByPath(CheminCartePrincipale);
            bool ajoutee = !scene.isLoaded;
            // La carte ouverte avec des changements pas enregistrés : on n'y touche pas (ils se mélangeraient à des centaines de remplacements).
            if (!ajoutee && scene.isDirty)
            {
                string refus = "La carte principale est ouverte avec des changements pas encore enregistrés : enregistre-les (Ctrl+S) " +
                               "ou annule-les, puis relance « Nature ». Rien n'a été fait.";
                Debug.LogWarning("Nature : " + refus);
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Nature : carte modifiée", refus, "OK");
                return;
            }
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Nature dans la carte principale ?",
                    "Chaque sapin, rocher et cactus de l'ancien décor est remplacé par un nouvel asset (souvent des centaines d'objets, " +
                    "sans Ctrl+Z). Une copie de CartePrincipale.unity est faite avant, dans Sauvegardes/Avant-nature-carte_<date>/." +
                    (ajoutee ? "\n\nLa carte n'est pas ouverte : elle est ouverte à côté, enregistrée, puis refermée."
                             : "\n\nLa carte est ouverte : elle est modifiée mais PAS enregistrée (Ctrl+S pour garder, fermer sans enregistrer pour annuler)."),
                    "Remplacer", "Annuler"))
                return;
            string copie = SauvegardeAvant.Faire("nature-carte", CheminCartePrincipale);
            if (copie == null)
            {
                Debug.LogError($"Nature : copie de sécurité de {CheminCartePrincipale} impossible : rien n'a été fait.");
                return;
            }
            AssetDatabase.Refresh();
            ImportAssetsExterieur.RefairePrefabs();
            string bilan;
            bool sauvee = false;
            try
            {
                if (ajoutee) scene = EditorSceneManager.OpenScene(CheminCartePrincipale, OpenSceneMode.Additive);   // à côté de la scène ouverte, refermée à la fin
                bilan = PasserALaNature(scene);
                EditorSceneManager.MarkSceneDirty(scene);
                // Enregistrée seulement si c'est nous qui l'avons ouverte : une carte que Benjamin a ouverte reste à lui (il enregistre ou non).
                if (ajoutee) sauvee = EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                if (ajoutee && scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
            AssetDatabase.SaveAssets();
            string etat = ajoutee ? (sauvee ? "Carte enregistrée." : "Carte NON ENREGISTRÉE.")
                                  : "Carte ouverte modifiée, PAS enregistrée : Ctrl+S pour garder, fermer sans enregistrer pour annuler.";
            Debug.Log($"Nature : {bilan} {etat} Copie d'avant : {copie}.");
        }

        static GameObject PrefabExterieur(string relatif)
        {
            var p = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsExterieur}{relatif}.prefab");
            if (!p) Debug.LogError($"Nature : prefab manquant : {relatif}. Lance « Ranch > Outils > Refaire les prefabs de l'extérieur ».");
            return p;
        }

        // Taille du modèle sans sa couche de neige.
        static Vector3 TailleModele(GameObject modele)
        {
            var taille = Vector3.zero;
            foreach (var f in modele.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!f.sharedMesh || f.name.StartsWith("Neige_")) continue;
                taille = Vector3.Max(taille, Vector3.Scale(f.sharedMesh.bounds.size, f.transform.lossyScale));
            }
            return taille;
        }

        static Remplacement Choix((string nom, float part)[] liste, string dossier, Func<GameObject, float> facteur, float enfoncement = 0f)
        {
            var r = new Remplacement { modeles = new GameObject[liste.Length], parts = new float[liste.Length], facteur = facteur, enfoncement = enfoncement };
            for (int i = 0; i < liste.Length; i++)
            {
                r.modeles[i] = PrefabExterieur($"{dossier}/{liste[i].nom}");
                r.parts[i] = liste[i].part;
            }
            return Array.Exists(r.modeles, m => !m) ? null : r;
        }

        // Toujours le même modèle pour la même place.
        static GameObject Tirer(Remplacement r, Vector3 p)
        {
            uint h = (uint)Mathf.RoundToInt(p.x * 17f) * 73856093u ^ (uint)Mathf.RoundToInt(p.z * 17f) * 19349663u;
            h ^= h >> 13;
            h *= 1274126177u;
            h ^= h >> 16;
            float total = 0f, tirage;
            foreach (var part in r.parts) total += part;
            tirage = (h & 0xFFFFFF) / 16777216f * total;
            for (int i = 0; i < r.parts.Length; i++)
            {
                tirage -= r.parts[i];
                if (tirage <= 0f) return r.modeles[i];
            }
            return r.modeles[r.modeles.Length - 1];
        }

        internal static string PasserALaNature(Scene scene)
        {
            float LargeurRocher(GameObject m)
            {
                var t = TailleModele(m);
                return LargeurAncienRocher / Mathf.Max(0.1f, Mathf.Max(t.x, t.z));
            }
            var sapins = Choix(SapinsCarte, "Arbres", _ => AgrandissementSapins);
            var rochers = Choix(RochersCarte, "Pierres", LargeurRocher, EnfoncementPierres);
            var rochersDesert = Choix(RochersDesertCarte, "Pierres", LargeurRocher, EnfoncementPierres);
            var cactus = Choix(new[] { ("Cactus_Saguaro", 1f) }, "Cactus", m => HauteurAncienCactus / Mathf.Max(0.1f, TailleModele(m).y));
            if (sapins == null || rochers == null || rochersDesert == null || cactus == null) return "rien de fait (prefabs manquants).";

            var table = new Dictionary<GameObject, Remplacement>();
            void Ancien(string nom, Remplacement r)
            {
                var p = TrouverPrefab(nom);
                if (p) table[p] = r;
            }
            Ancien("Sapin", sapins);
            Ancien("Arbre", sapins);
            Ancien("Rocher", rochers);
            Ancien("RocherRouge", rochersDesert);
            Ancien("Cactus", cactus);

            // ─ le décor, remplacé sur place
            var cibles = new List<(GameObject objet, Remplacement r)>();
            foreach (var racine in scene.GetRootGameObjects())
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                {
                    if (!PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)) continue;
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(t.gameObject);
                    // les arbres de rue d'une ville (groupe « Mobilier ») ne deviennent pas des sapins (2026-11-10, Benjamin : des sapins
                    // étaient sur les trottoirs) : ils restent tels quels
                    if (source && source.name == "Arbre" && (DansUnGroupe(t, "Mobilier") || ArbreDeJardin(t))) continue;
                    if (source && table.TryGetValue(source, out var r)) cibles.Add((t.gameObject, r));
                }
            var compte = new Dictionary<string, int>();
            foreach (var (ancien, r) in cibles)
            {
                var t = ancien.transform;
                var modele = Tirer(r, t.position);
                var neuf = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene);
                var n = neuf.transform;
                n.SetParent(t.parent, false);
                float facteur = r.facteur(modele);
                n.localScale = Vector3.Scale(modele.transform.localScale, t.localScale * facteur);
                n.SetPositionAndRotation(t.position - Vector3.up * (r.enfoncement * TailleModele(modele).y * n.lossyScale.y), t.rotation);
                n.SetSiblingIndex(t.GetSiblingIndex());
                neuf.name = ancien.name;
                neuf.SetActive(ancien.activeSelf);
                UnityEngine.Object.DestroyImmediate(ancien);
                compte[modele.name] = compte.TryGetValue(modele.name, out int c) ? c + 1 : 1;
            }

            // ─ l'herbe : les données restent au terrain, il ne les dessine plus
            int terrains = 0;
            foreach (var racine in scene.GetRootGameObjects())
                foreach (var terrain in racine.GetComponentsInChildren<Terrain>(true))
                {
                    terrain.detailObjectDistance = 0f;
                    EditorUtility.SetDirty(terrain);
                    terrains++;
                }
            var herbe = PrefabHerbeDessinee();
            if (herbe && !Trouve<HerbeDessinee>(scene)) PrefabUtility.InstantiatePrefab(herbe, scene);

            // ─ la saison et le vent
            GameObject Nouveau(string nom)
            {
                var go = new GameObject(nom);
                SceneManager.MoveGameObjectToScene(go, scene);
                return go;
            }
            if (!Trouve<Saison>(scene))
            {
                var saison = Nouveau("Saison").AddComponent<Saison>();
                var so = new SerializedObject(saison);
                so.FindProperty("temps").objectReferenceValue = Trouve<Temps>(scene);
                var reglages = AssetDatabase.FindAssets("t:ReglagesRanch");
                if (reglages.Length > 0)
                    so.FindProperty("reglages").objectReferenceValue = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(AssetDatabase.GUIDToAssetPath(reglages[0]));
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (!Trouve<NeigeSapins>(scene)) Trouve<Saison>(scene).gameObject.AddComponent<NeigeSapins>();
            if (!Trouve<Vent>(scene)) Nouveau("Vent").AddComponent<Vent>();

            var detail = new List<string>();
            foreach (var e in compte) detail.Add($"{e.Key} {e.Value}");
            detail.Sort();
            return $"{cibles.Count} objets remplacés ({string.Join(", ", detail)}) ; {terrains} terrain(s) sans dessin d'herbe.";
        }

        static T Trouve<T>(Scene scene) where T : Component
        {
            foreach (var racine in scene.GetRootGameObjects())
            {
                var c = racine.GetComponentInChildren<T>(true);
                if (c) return c;
            }
            return null;
        }

        static Mesh MaillageHerbe(string nom)
        {
            foreach (var a in AssetDatabase.LoadAllAssetsAtPath($"{ModelesExterieur}Herbe/{nom}.fbx"))
                if (a is Mesh m) return m;
            Debug.LogError($"Nature : maillage d'herbe manquant : {nom}.fbx");
            return null;
        }

        // Créé s'il manque, jamais écrasé : les réglages de l'herbe se font sur ce prefab.
        static GameObject PrefabHerbeDessinee()
        {
            var existant = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefabHerbeDessinee);
            if (existant) return existant;
            var racine = new GameObject("HerbeDessinee");
            var so = new SerializedObject(racine.AddComponent<HerbeDessinee>());
            so.FindProperty("plaqueRase").objectReferenceValue = MaillageHerbe("Herbe_Courte_Rase");
            so.FindProperty("plaqueMoyenne").objectReferenceValue = MaillageHerbe("Herbe_Courte_Moyenne");
            so.FindProperty("plaquePleine").objectReferenceValue = MaillageHerbe("Herbe_Courte_Pleine");
            so.FindProperty("plaqueLod1").objectReferenceValue = MaillageHerbe("Herbe_LOD1_Saisons");
            so.FindProperty("plaqueLod2").objectReferenceValue = MaillageHerbe("Herbe_LOD2_Saisons");
            var materiau = ImportAssetsExterieur.MateriauHerbeSaisons();
            materiau.enableInstancing = true;
            EditorUtility.SetDirty(materiau);
            so.FindProperty("materiau").objectReferenceValue = materiau;
            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefabHerbeDessinee);
            UnityEngine.Object.DestroyImmediate(racine);
            return prefab;
        }
    }

    // Lance la migration quand le fichier Logs/Vitrine/nature.txt existe (posé par Claude : l'éditeur de Benjamin reste ouvert).
    // Depuis le 2026-11-17, MigrerNature demande d'abord à Benjamin (dialogue), refuse si la carte ouverte est modifiée, et copie la carte avant.
    [InitializeOnLoad]
    static class DemandeNatureCarte
    {
        const string Demande = "Logs/Vitrine/nature.txt";
        static double prochainCoup;

        static DemandeNatureCarte() => EditorApplication.update += Surveiller;

        static void Surveiller()
        {
            if (EditorApplication.timeSinceStartup < prochainCoup) return;
            prochainCoup = EditorApplication.timeSinceStartup + 2.0;
            if (!File.Exists(Demande) || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            File.Delete(Demande);
            ConstructeurScene.MigrerNature();
        }
    }
}

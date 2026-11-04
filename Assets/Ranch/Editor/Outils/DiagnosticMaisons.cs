using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Diagnostic des maillages des maisons importés (Docs/Maisons.md), lancé par Claude : le fichier Logs/Vitrine/diag.txt (posé à la main)
    // fait écrire Logs/Vitrine/diag_resultat.txt hors du mode Play (les maillages ne sont pas lisibles en jeu) : pour quelques modèles,
    // l'étendue de chaque canal d'UV (0 à 3) et des couleurs des sommets.
    [InitializeOnLoad]
    static class DiagnosticMaisons
    {
        const string Demande = "Logs/Vitrine/diag.txt";
        static double prochain;

        static DiagnosticMaisons() => EditorApplication.update += () =>
        {
            if (EditorApplication.timeSinceStartup < prochain) return;
            prochain = EditorApplication.timeSinceStartup + 2.0;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            if (File.Exists("Logs/Vitrine/prefabs.txt"))   // compléter les prefabs (portes, fenêtres) et fermer les portes des maisons
            {
                File.Delete("Logs/Vitrine/prefabs.txt");
                ImportAssetsMaisons.CreerPrefabsManquants();
                ImportAssetsMaisons.FermerPortesDesMaisons();
                File.WriteAllText("Logs/Vitrine/prefabs_fait.txt", System.DateTime.Now.ToString());
            }
            if (!File.Exists(Demande)) return;
            File.Delete(Demande);
            Lancer();
        };

        static void Arbre(Transform t, int n, StringBuilder sb)
        {
            var r = t.GetComponent<Renderer>();
            var lg = t.GetComponent<LODGroup>();
            string lods = lg ? " LODGroup[" + string.Join(" | ", lg.GetLODs().Select(l => string.Join(",", l.renderers.Where(x => x).Select(x => x.name)))) + "]" : "";
            var mf = t.GetComponent<MeshFilter>();
            string b = mf && mf.sharedMesh ? $" bornes locales {mf.sharedMesh.bounds.min:F2}..{mf.sharedMesh.bounds.max:F2}" : "";
            sb.AppendLine(new string(' ', 2 * n) + t.name + (r ? $" (rendu {(r.enabled ? "actif" : "COUPÉ")})" : "") +
                          $" pos {t.localPosition:F3} rot {t.localEulerAngles:F1} éch {t.localScale:F2}" + b + lods);
            foreach (Transform e in t) Arbre(e, n + 1, sb);
        }

        static void Lancer()
        {
            ImportAssetsMaisons.LierTextures();
            var sb = new StringBuilder();
            foreach (var p in new[] { "Assets/Ranch/Genere/Textures/Personnalisable/BoisFil.png", "Assets/Ranch/Genere/Textures/Personnalisable/PaletteDefaut.png" })
            {
                var tous = AssetDatabase.LoadAllAssetsAtPath(p);
                var imp = AssetImporter.GetAtPath(p);
                sb.AppendLine($"{p} : importeur {imp?.GetType().Name ?? "AUCUN"}, type principal {AssetDatabase.GetMainAssetTypeAtPath(p)?.Name ?? "?"}, " +
                              $"objets [{string.Join(", ", tous.Select(o => o.GetType().Name))}]" +
                              (imp is TextureImporter ti ? $", textureType {ti.textureType}, shape {ti.textureShape}" : ""));
            }
            foreach (var chemin in new[] { "Assets/Ranch/Modeles/Maisons/PetiteMaison/Murs/Mur_Plein_2m.fbx",
                                           "Assets/Ranch/Modeles/Maisons/GrandeMaison/Murs/MurV_Plein_2m.fbx" })
            {
                foreach (var f in AssetDatabase.LoadAllAssetsAtPath(chemin).OfType<Mesh>().Where(m => m.name.EndsWith("LOD0")))
                {
                    sb.AppendLine($"{chemin} / {f.name} : {f.vertexCount} sommets, lisible {f.isReadable}");
                    for (int canal = 0; canal < 4; canal++)
                    {
                        var uv = new System.Collections.Generic.List<Vector2>();
                        f.GetUVs(canal, uv);
                        if (uv.Count == 0) { sb.AppendLine($"  UV{canal} : absent"); continue; }
                        sb.AppendLine($"  UV{canal} : x {uv.Min(u => u.x):F3}..{uv.Max(u => u.x):F3}  y {uv.Min(u => u.y):F3}..{uv.Max(u => u.y):F3}  " +
                                      $"valeurs x distinctes {uv.Select(u => Mathf.Round(u.x * 1000)).Distinct().Count()}");
                    }
                    var c = f.colors;
                    sb.AppendLine(c.Length == 0 ? "  couleurs : absentes" : $"  couleurs : r {c.Min(v => v.r):F3}..{c.Max(v => v.r):F3}");
                }
            }
            var mat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Ranch/Genere/Materiaux/Personnalisable/M_Ranch.mat");
            if (mat)
                foreach (var p in new[] { "_FilBois", "_FilLisse", "_Palette" })
                {
                    var t = mat.GetTexture(p);
                    sb.AppendLine($"M_Ranch.{p} = {(t ? $"{t.name} {t.width}x{t.height} {t.filterMode} aniso {t.anisoLevel}" : "AUCUNE")}");
                }
            var pf = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Prefabs/Maisons/PetiteMaison/Murs/Mur_Plein_2m.prefab");
            if (pf)
                foreach (var r in pf.GetComponentsInChildren<MeshRenderer>(true).Take(2))
                    sb.AppendLine($"prefab {r.name} : matériau {r.sharedMaterial?.name} shader {r.sharedMaterial?.shader.name} FilBois {r.sharedMaterial?.GetTexture("_FilBois")?.name ?? "AUCUNE"}");
            var fen = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Ranch/Modeles/Maisons/PetiteMaison/Murs/Mur_Fenetre_2m.fbx");
            if (fen)
                foreach (var r in fen.GetComponentsInChildren<MeshRenderer>().Where(x => x.name.EndsWith("LOD0")))
                {
                    var me = r.GetComponent<MeshFilter>().sharedMesh;
                    for (int s = 0; s < me.subMeshCount; s++)
                    {
                        var d = me.GetSubMesh(s);
                        var c = me.colors;
                        var tri = me.GetTriangles(s);
                        var moy = tri.Length > 0 ? tri.Select(i => c[i]).Aggregate(Color.clear, (a, b) => a + b) / tri.Length : Color.clear;
                        sb.AppendLine($"vitres : sous-maillage {s} : {d.indexCount / 3} triangles, matériau {r.sharedMaterials.ElementAtOrDefault(s)?.name}, couleur moyenne {moy}");
                    }
                }
            foreach (var p in new[] { "Assets/Ranch/Modeles/Mobilier/Chambre/Lit_Simple.fbx", "Assets/Ranch/Prefabs/Mobilier/Chambre/Lit_Double.prefab" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(p);
                sb.AppendLine("== " + p);
                if (go) Arbre(go.transform, 0, sb);
            }
            Directory.CreateDirectory("Logs/Vitrine");
            File.WriteAllText("Logs/Vitrine/diag_resultat.txt", sb.ToString());
        }
    }
}

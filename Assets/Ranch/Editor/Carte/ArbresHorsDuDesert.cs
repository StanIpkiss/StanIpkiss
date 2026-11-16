using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // « Ranch > Carte > Retirer tous les arbres du désert » (2026-11-12, Benjamin : la gomme à arbres ne prenait pas ses arbres du désert,
    // « au pire enlève tous les arbres dans le désert »). Le désert = la zone « Territoire des Reed — désert » si elle est posée, sinon le
    // sable et la roche rouge du terrain. Tout ce qui est un sapin, quelle que soit sa forme, y est retiré :
    //  1. les arbres du terrain (tous les terrains) ;
    //  2. les « détails » du terrain dont le modèle est un sapin (shader Ranch/Sapin) ;
    //  3. les objets dessinés avec un matériau Ranch/Sapin (ou nommés Sapin…) : on retire leur prefab entier (ou leur groupe de niveaux de
    //     détail), même s'il est rangé dans un autre groupe ;
    //  4. les capsules de collision des troncs.
    // AVANT : copie de la scène (fichier) et des données des terrains dans Sauvegardes/ArbresDesert_<date>/ ; Ctrl+Z défait aussi. Ensuite :
    // feuilles mortes recalculées. La console dit combien de chaque sorte ont été trouvés (pour savoir ce qu'étaient ces arbres).
    public static partial class ConstructeurScene
    {
        [OutilRanch("Ranch/Carte/Retirer tous les arbres du désert")]
        static void RetirerArbresDuDesert()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var zone = UnityEngine.Object.FindObjectsByType<TerritoireClan>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .FirstOrDefault(t => t.clan == Clan.Reed && t.name == NomZoneDesertReed);
            Func<Vector3, bool> dansLeDesert = zone ? (Func<Vector3, bool>)(p => zone.Contient(p)) : EstDuDesert;
            if (!EditorUtility.DisplayDialog("Retirer tous les arbres du désert",
                    $"Tous les sapins {(zone ? "dans la zone du désert des Reed" : "sur le sable et la roche rouge")} vont être retirés (arbres du terrain, " +
                    "objets, détails du terrain, collisions). Une copie de la scène et des terrains est faite avant ; Ctrl+Z défait aussi.", "Retirer", "Annuler")) return;

            string dossier = $"Sauvegardes/ArbresDesert_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
            Directory.CreateDirectory(dossier);
            if (!string.IsNullOrEmpty(scene.path) && File.Exists(scene.path)) File.Copy(scene.path, Path.Combine(dossier, Path.GetFileName(scene.path)), true);
            Undo.SetCurrentGroupName("Retirer les arbres du désert");
            int groupe = Undo.GetCurrentGroup();
            int arbresTerrain = 0, details = 0, objets = 0, capsules = 0;

            foreach (var t in Terrain.activeTerrains)
            {
                var d = t ? t.terrainData : null;
                if (!d) continue;
                string chemin = AssetDatabase.GetAssetPath(d);
                if (!string.IsNullOrEmpty(chemin) && File.Exists(chemin)) File.Copy(chemin, Path.Combine(dossier, t.name + "_" + Path.GetFileName(chemin)), true);
                Vector3 o = t.GetPosition(), taille = d.size;
                Undo.RegisterCompleteObjectUndo(d, "Retirer les arbres du désert");

                // 1. arbres du terrain
                var arbres = d.treeInstances;
                var gardes = arbres.Where(a => !dansLeDesert(new Vector3(o.x + a.position.x * taille.x, 0f, o.z + a.position.z * taille.z))).ToArray();
                if (gardes.Length != arbres.Length) { arbresTerrain += arbres.Length - gardes.Length; d.treeInstances = gardes; }

                // 2. détails du terrain dont le modèle est un sapin
                var protos = d.detailPrototypes;
                for (int l = 0; l < protos.Length; l++)
                {
                    if (!EstUnSapin(protos[l].prototype)) continue;
                    var carte = d.GetDetailLayer(0, 0, d.detailWidth, d.detailHeight, l);
                    bool change = false;
                    for (int y = 0; y < d.detailHeight; y++)
                        for (int x = 0; x < d.detailWidth; x++)
                        {
                            if (carte[y, x] == 0) continue;
                            var p = new Vector3(o.x + (x + 0.5f) / d.detailWidth * taille.x, 0f, o.z + (y + 0.5f) / d.detailHeight * taille.z);
                            if (!dansLeDesert(p)) continue;
                            details += carte[y, x];
                            carte[y, x] = 0;
                            change = true;
                        }
                    if (change) d.SetDetailLayer(0, 0, l, carte);
                }
                t.Flush();
                EditorUtility.SetDirty(d);
            }

            // 3. objets dessinés en sapin (leur prefab entier, ou leur groupe de niveaux de détail)
            var racines = new HashSet<GameObject>();
            foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r.gameObject.scene != scene || !RenduDeSapin(r) || !dansLeDesert(r.bounds.center)) continue;
                // le prefab du sapin (le plus proche) s'il ne contient QUE du sapin ; sinon (un gros décor qui le contient) : seulement son
                // groupe de niveaux de détail, ou le rendu lui-même — jamais tout le décor
                var racine = PrefabUtility.GetNearestPrefabInstanceRoot(r.gameObject);
                if (!racine || racine.GetComponentsInChildren<Renderer>(true).Any(autre => !RenduDeSapin(autre)))
                {
                    var lod = r.GetComponentInParent<LODGroup>();
                    racine = lod && lod.GetComponentsInChildren<Renderer>(true).All(RenduDeSapin) ? lod.gameObject : r.gameObject;
                }
                if (racine.GetComponent<Terrain>()) continue;
                racines.Add(racine);
            }
            foreach (var go in racines) { if (go) { Undo.DestroyObjectImmediate(go); objets++; } }

            // 4. capsules des troncs
            var collisions = GameObject.Find("Arbres du terrain (collisions)");
            if (collisions)
                foreach (var c in collisions.GetComponentsInChildren<CapsuleCollider>(true))
                    if (dansLeDesert(c.transform.TransformPoint(c.center))) { Undo.DestroyObjectImmediate(c); capsules++; }

            Undo.CollapseUndoOperations(groupe);
            EditorSceneManager.MarkSceneDirty(scene);
            string feuilles = CarteFeuillesAutomne();
            Debug.Log($"Arbres du désert retirés : {arbresTerrain} arbre(s) du terrain, {details} sapin(s) peints en détails du terrain, {objets} objet(s) sapin, " +
                      $"{capsules} capsule(s) de tronc. Copie d'avant : {dossier}/. {feuilles} Enregistre la scène (Ctrl+S).");
            if (arbresTerrain + details + objets == 0)
                Debug.LogWarning("Arbres du désert : AUCUN sapin trouvé dans le désert. Sélectionne un de ces arbres (ou l'objet sous lui) et dis à Claude son nom dans la hiérarchie.");
        }

        static bool EstUnSapin(GameObject modele) =>
            modele && (modele.name.StartsWith("Sapin") || modele.GetComponentsInChildren<Renderer>(true).Any(RenduDeSapin));

        static bool RenduDeSapin(Renderer r)
        {
            if (r.name.StartsWith("Sapin")) return true;
            foreach (var m in r.sharedMaterials)
                if (m && m.shader && m.shader.name.Contains("Sapin")) return true;
            return false;
        }
    }
}

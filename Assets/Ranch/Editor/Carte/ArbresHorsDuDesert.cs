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
            // (2026-12-08, Benjamin : « tu peux supprimer tous les arbres côté désert », vue sur le désert et ses montagnes rouges) tout le
            // CÔTÉ DÉSERT : la zone des Reed, le sable et la roche rouge, et la région du désert de la carte (PartDesert, celle qui fait le
            // relief rouge, collines comprises)
            Func<Vector3, bool> dansLeDesert = p => (zone && zone.Contient(p)) || EstDuDesert(p) || PartDesert(p.x, p.z) > PartDesertArbres;
            if (!EditorUtility.DisplayDialog("Retirer tous les arbres du désert",
                    "Tous les sapins du côté désert (la zone des Reed, le sable, la roche rouge, les collines du désert) vont être retirés : arbres du terrain, " +
                    "arbres dessinés en série (zone de jeu et forêt des collines), objets, détails du terrain, collisions (aussi dans les autres scènes de ce terrain). " +
                    "Une copie de la scène, des terrains et des données des arbres est faite avant.", "Retirer", "Annuler")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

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

            // 5. les arbres dessinés en série (zone de jeu, forêt des collines) : données, relevés (« remettre » ne les rend pas), capsules des
            //    autres scènes du terrain
            int enSerie = RetirerDesertEnSerie(dansLeDesert, dossier, scene, out string bilanSerie);
            EditorSceneManager.SaveScene(scene);

            string feuilles = CarteFeuillesAutomne();
            string bilan = $"Arbres du désert retirés : {arbresTerrain} arbre(s) du terrain, {enSerie} arbre(s) dessinés en série ({bilanSerie}), " +
                           $"{details} sapin(s) peints en détails du terrain, {objets} objet(s) sapin, {capsules} capsule(s) de tronc dans cette scène. " +
                           $"Copie d'avant : {dossier}/. {feuilles}";
            Debug.Log(bilan);
            Directory.CreateDirectory("Logs/Tests");
            File.WriteAllText("Logs/Tests/arbres_desert.txt", bilan + "\n", System.Text.Encoding.UTF8);
            if (arbresTerrain + details + objets + enSerie == 0)
                Debug.LogWarning("Arbres du désert : AUCUN sapin trouvé dans le désert. Sélectionne un de ces arbres (ou l'objet sous lui) et dis à Claude son nom dans la hiérarchie.");
        }

        // La région du désert (PartDesert) au-delà de laquelle un arbre est « côté désert ».
        const float PartDesertArbres = 0.15f;

        // Les arbres en série du côté désert : retirés des données (sapins, pointes, triangles de la nappe), des relevés et des capsules
        // des autres scènes du terrain. Rend le nombre d'arbres retirés.
        static int RetirerDesertEnSerie(Func<Vector3, bool> dedans, string dossier, UnityEngine.SceneManagement.Scene active, out string bilan)
        {
            var faits = new List<string>();
            int total = 0;
            foreach (var chemin in new[] { CheminDonneesArbresZone, CheminDonneesForet })
            {
                var d = AssetDatabase.LoadAssetAtPath<ForetDesCollinesDonnees>(chemin);
                if (!d) continue;
                File.Copy(chemin, Path.Combine(dossier, Path.GetFileName(chemin)), true);
                int avant = (d.sapins?.Length ?? 0) + (d.pointes?.Length ?? 0);
                if (d.sapins != null) d.sapins = d.sapins.Where(a => !dedans(a.pied)).ToArray();
                if (d.pointes != null) d.pointes = d.pointes.Where(a => !dedans(a.pied)).ToArray();
                int retires = avant - (d.sapins?.Length ?? 0) - (d.pointes?.Length ?? 0), triangles = 0;
                if (d.nappe != null)
                    foreach (var m in d.nappe)
                    {
                        if (!m) continue;
                        var sommets = m.vertices;
                        var tri = m.GetTriangles(0);
                        var gardes = new List<int>(tri.Length);
                        for (int i = 0; i + 2 < tri.Length; i += 3)
                        {
                            var centre = (sommets[tri[i]] + sommets[tri[i + 1]] + sommets[tri[i + 2]]) / 3f;
                            if (dedans(centre)) { triangles++; continue; }
                            gardes.Add(tri[i]); gardes.Add(tri[i + 1]); gardes.Add(tri[i + 2]);
                        }
                        if (gardes.Count != tri.Length) { m.SetTriangles(gardes, 0); EditorUtility.SetDirty(m); }
                    }
                if (retires > 0 || triangles > 0) d.bilan += $" ; {retires} retirés côté désert le {DateTime.Now:yyyy-MM-dd}";
                EditorUtility.SetDirty(d);
                total += retires;
                faits.Add($"{Path.GetFileNameWithoutExtension(chemin)} : {retires}" + (triangles > 0 ? $" (+ {triangles} triangles de canopée)" : ""));
            }
            AssetDatabase.SaveAssets();
            foreach (var f in UnityEngine.Object.FindObjectsByType<ForetDesCollines>(FindObjectsSortMode.None)) f.Refaire();

            // les relevés : « remettre » ne doit pas rendre ces arbres au terrain
            var origine = new Vector3(-TailleRelief / 2f, -ProfondeurSousVallee, -TailleRelief / 2f);
            void Filtrer(ReleveForet releve, string dossierReleve, string fichier)
            {
                if (releve == null) return;
                var donnees = AssetDatabase.LoadAssetAtPath<TerrainData>(releve.terrain);
                if (!donnees) return;
                int avant = releve.sapins.Count;
                releve.sapins.RemoveAll(s => dedans(origine + Vector3.Scale(s.position, donnees.size)));
                if (releve.sapins.Count == avant) return;
                string chemin = Path.Combine(dossierReleve, fichier);
                File.Copy(chemin, Path.Combine(dossier, fichier), true);
                File.WriteAllText(chemin, JsonUtility.ToJson(releve));
                faits.Add($"relevé {fichier} : {avant - releve.sapins.Count} retirés");
            }
            Filtrer(LireReleveArbresZone(out string dz), dz, "arbres-zone.json");
            Filtrer(LireReleveForet(out string df), df, "sapins-retires.json");

            // les capsules des troncs dans les autres scènes du terrain
            foreach (var s in ScenesDuTerrain(DossierCarte + "/Relief.asset"))
            {
                if (s == active.path) continue;
                File.Copy(s, Path.Combine(dossier, Path.GetFileName(s)), true);
                faits.Add(DansChaqueScene(s, sc =>
                {
                    int n = 0;
                    foreach (var c in CapsulesDesTroncs(sc).ToList())
                        if (dedans(c.transform.TransformPoint(c.center))) { UnityEngine.Object.DestroyImmediate(c); n++; }
                    return $"{n} capsules retirées";
                }));
            }
            bilan = string.Join(" ; ", faits);
            return total;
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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les sapins de la carte en ARBRES DU TERRAIN (2026-11-10, Benjamin : le Play mettait longtemps ; mesuré : 6,1 s pour recharger la carte,
    // 65 Mo, ~11 000 sapins de ~30 objets chacun). Un arbre du terrain n'est qu'une ligne dans les données du terrain (position, rotation,
    // échelle) : la scène ne les relit plus objet par objet, Unity les dessine en groupe (le shader Ranch/Sapin le permet : vent, saisons,
    // niveaux de détail gardés).
    //
    // « Ranch > Carte > Sapins : passer en arbres du terrain » (scène ouverte, enregistrée) :
    //  1. COPIE d'abord (Sauvegardes/Sapins-avant-terrain_<date>/) : le fichier de la scène et les données de chaque terrain ;
    //  2. un prefab « arbre du terrain » par sorte de sapin (Prefabs/Exterieur/Arbres/Terrain/<sapin>_Terrain) : le même sapin, mêmes
    //     maillages et matériaux, sa couche de neige rangée dans ses niveaux de détail (Unity ne dessine que le LODGroup de la racine), sans
    //     collider. Les prefabs de Benjamin ne sont pas touchés ;
    //  3. chaque sapin actif posé sur un terrain, droit (penché de moins de 3°), qui n'est pas dans un autre prefab, devient un arbre de
    //     ce terrain (même position, rotation, échelle) ; les autres restent des objets (comptés dans le bilan) ;
    //  4. leurs COLLISIONS restent de vraies capsules (pas celles du terrain : les bêtes, les employés et le reste du jeu ignorent le
    //     collider du terrain, ils prendraient les troncs pour du sol) : sous « Arbres du terrain (collisions) », une capsule par tronc,
    //     rangées par carrés de 64 m (quelques centaines d'objets au lieu de centaines de milliers) ;
    //  5. le relevé de chaque sapin retiré (prefab, parent, place, nom) : Sauvegardes/Sapins-avant-terrain_<date>/sapins.json.
    // « Ranch > Carte > Sapins : remettre en objets » : refait les sapins à partir du dernier relevé (prefab, parent, place) et retire les
    // arbres du terrain et les capsules ajoutés. Les autres réglages des terrains ne sont pas touchés.
    // Après le passage, les commandes qui travaillent sur les sapins-objets (NatureCarte, SapinsSurLesRoutes, poser au sol…) ne voient plus
    // ceux du terrain : les remettre en objets d'abord. La carte des feuilles mortes (CarteFeuillesAutomne) lit les deux.
    public static class SapinsEnArbresTerrain
    {
        const string DossierPrototypes = "Assets/Ranch/Prefabs/Exterieur/Arbres/Terrain";
        const string DossierSapins = "Assets/Ranch/Prefabs/Exterieur/Arbres/";
        const string RacineCollisions = "Arbres du terrain (collisions)";
        const string FichierDernier = "Sauvegardes/Sapins-terrain-dernier.txt";
        const float CarreCollisions = 64f, PencheMax = 3f;

        [Serializable] class Releve { public List<Sapin> sapins = new List<Sapin>(); public List<string> prototypes = new List<string>(); }

        [Serializable]
        class Sapin
        {
            public string prefab, parent, nom;
            public int rang, couche;
            public Vector3 position, echelle;
            public Quaternion rotation;
            public bool statique;
        }

        [OutilRanch("Ranch/Carte/Sapins : passer en arbres du terrain (Play plus rapide)")]
        static void Passer()
        {
            if (ConstructeurScene.RefuserSiArbresZoneEnSerie("Sapins : passer en arbres du terrain")) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Sapins : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(scene.path)) { Debug.LogError("Sapins : la scène n'est pas enregistrée."); return; }
            if (scene.isDirty)
            {
                if (!EditorUtility.DisplayDialog("Sapins en arbres du terrain", "La scène a des changements pas encore enregistrés. Il faut l'enregistrer " +
                                                 "d'abord (la copie de sécurité est faite depuis le fichier).", "Enregistrer et continuer", "Annuler")) return;
                EditorSceneManager.SaveScene(scene);
            }
            var terrains = Terrain.activeTerrains.Where(t => t && t.gameObject.scene == scene && t.terrainData).ToList();
            if (terrains.Count == 0) { Debug.LogError("Sapins : aucun terrain dans la scène ouverte."); return; }

            // les sapins à passer
            var tous = new List<GameObject>();
            foreach (var racine in scene.GetRootGameObjects())
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                    if (EstSapin(t.gameObject)) tous.Add(t.gameObject);
            if (tous.Count == 0) { Debug.Log("Sapins : aucun sapin-objet dans la scène (déjà passés ?)."); return; }
            if (!EditorUtility.DisplayDialog("Sapins en arbres du terrain",
                    $"{tous.Count} sapins trouvés. Ils vont devenir des arbres du terrain (même place, même aspect), leurs collisions des capsules simples.\n\n" +
                    "Une copie de la scène et des terrains est faite avant ; « Ranch > Carte > Sapins : remettre en objets » revient en arrière.", "Passer", "Annuler")) return;

            string date = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            string dossier = $"Sauvegardes/Sapins-avant-terrain_{date}";
            Directory.CreateDirectory(dossier);
            File.Copy(scene.path, Path.Combine(dossier, Path.GetFileName(scene.path)), true);
            foreach (var t in terrains)
            {
                string chemin = AssetDatabase.GetAssetPath(t.terrainData);
                if (!string.IsNullOrEmpty(chemin) && File.Exists(chemin)) File.Copy(chemin, Path.Combine(dossier, t.name + "_" + Path.GetFileName(chemin)), true);
            }

            var releve = new Releve();
            var prototypes = new Dictionary<GameObject, GameObject>();   // prefab du sapin → prefab « arbre du terrain »
            var nouveaux = terrains.ToDictionary(t => t, t => new List<TreeInstance>());
            var protos = terrains.ToDictionary(t => t, t => t.terrainData.treePrototypes.ToList());
            var aRetirer = new List<GameObject>();
            int inactifs = 0, penches = 0, horsTerrain = 0, dansUnPrefab = 0;
            // les capsules des troncs : notées pendant le tri, posées après (un « Annuler » ne laisse rien dans la scène)
            var capsules = new List<(Vector3 centre, float rayon, float hauteur, int couche, PhysicsMaterial matiere)>();
            GameObject racineCollisions = null;

            try
            {
                for (int i = 0; i < tous.Count; i++)
                {
                    if (i % 200 == 0 && EditorUtility.DisplayCancelableProgressBar("Sapins en arbres du terrain", $"{i} / {tous.Count}", i / (float)tous.Count))
                    {
                        Debug.LogWarning("Sapins : annulé avant la fin : rien n'a été changé.");
                        return;
                    }
                    var go = tous[i];
                    if (!go.activeInHierarchy) { inactifs++; continue; }
                    if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go)) { dansUnPrefab++; continue; }
                    var tr = go.transform;
                    if (Vector3.Angle(tr.up, Vector3.up) > PencheMax) { penches++; continue; }
                    var terrain = TerrainSous(terrains, tr.position);
                    if (!terrain) { horsTerrain++; continue; }
                    var source = PrefabUtility.GetCorrespondingObjectFromSource(go);
                    if (!prototypes.TryGetValue(source, out var proto))
                    {
                        proto = Prototype(source);
                        if (!proto) { dansUnPrefab++; continue; }
                        prototypes[source] = proto;
                        releve.prototypes.Add(AssetDatabase.GetAssetPath(proto));
                    }
                    var liste = protos[terrain];
                    int index = liste.FindIndex(p => p.prefab == proto);
                    if (index < 0) { liste.Add(new TreePrototype { prefab = proto }); index = liste.Count - 1; }

                    var donnees = terrain.terrainData;
                    Vector3 o = terrain.transform.position, taille = donnees.size, p = tr.position;
                    Vector3 local = new Vector3((p.x - o.x) / taille.x, (p.y - o.y) / taille.y, (p.z - o.z) / taille.z);
                    if (local.y < 0f || local.y > 1f) { horsTerrain++; continue; }
                    nouveaux[terrain].Add(new TreeInstance
                    {
                        position = local,
                        rotation = tr.eulerAngles.y * Mathf.Deg2Rad,
                        widthScale = (tr.lossyScale.x + tr.lossyScale.z) / 2f,
                        heightScale = tr.lossyScale.y,
                        color = Color.white,
                        lightmapColor = Color.white,
                        prototypeIndex = index,
                    });

                    // la capsule du tronc (celle de l'instance, avec ses réglages), dans son carré
                    var capsule = go.GetComponent<CapsuleCollider>();
                    if (capsule && capsule.enabled && !capsule.isTrigger)
                        capsules.Add((tr.TransformPoint(capsule.center), capsule.radius * Mathf.Max(Mathf.Abs(tr.lossyScale.x), Mathf.Abs(tr.lossyScale.z)),
                            capsule.height * Mathf.Abs(tr.lossyScale.y), go.layer, capsule.sharedMaterial));

                    releve.sapins.Add(new Sapin
                    {
                        prefab = AssetDatabase.GetAssetPath(source),
                        parent = Chemin(tr.parent),
                        nom = go.name,
                        rang = tr.GetSiblingIndex(),
                        couche = go.layer,
                        position = tr.localPosition,
                        rotation = tr.localRotation,
                        echelle = tr.localScale,
                        statique = go.isStatic,
                    });
                    aRetirer.Add(go);
                }

                // les terrains d'abord (si quelque chose casse ici, aucun sapin n'a encore été retiré)
                foreach (var t in terrains)
                {
                    if (nouveaux[t].Count == 0) continue;
                    var donnees = t.terrainData;
                    donnees.treePrototypes = protos[t].ToArray();
                    donnees.treeInstances = donnees.treeInstances.Concat(nouveaux[t]).ToArray();
                    // pas de panneaux (le shader n'en a pas) : le niveau de détail de chaque sapin décide quand il disparaît
                    t.treeDistance = Mathf.Max(t.treeDistance, 3000f);
                    t.treeBillboardDistance = Mathf.Max(t.treeBillboardDistance, t.treeDistance);
                    t.drawTreesAndFoliage = true;
                    t.Flush();
                    EditorUtility.SetDirty(donnees);
                    EditorUtility.SetDirty(t);
                }
                File.WriteAllText(Path.Combine(dossier, "sapins.json"), JsonUtility.ToJson(releve));
                File.WriteAllText(FichierDernier, dossier);

                // les capsules des troncs, une par sapin, rangées par carrés de 64 m
                racineCollisions = GameObject.Find(RacineCollisions) ?? new GameObject(RacineCollisions);
                racineCollisions.isStatic = true;
                var carres = new Dictionary<(int, int), GameObject>();
                foreach (Transform enfant in racineCollisions.transform) carres[CleDe(enfant.position)] = enfant.gameObject;
                foreach (var (centre, rayon, hauteur, couche, matiere) in capsules)
                {
                    var cle = CleDe(centre);
                    if (!carres.TryGetValue(cle, out var carre))
                    {
                        carre = new GameObject($"Carre {cle.Item1} {cle.Item2}") { layer = couche, isStatic = true };
                        carre.transform.SetParent(racineCollisions.transform, false);
                        carre.transform.position = new Vector3(cle.Item1 * CarreCollisions, 0f, cle.Item2 * CarreCollisions);
                        carres[cle] = carre;
                    }
                    var c = carre.AddComponent<CapsuleCollider>();
                    c.direction = 1;
                    c.center = centre - carre.transform.position;
                    c.radius = rayon;
                    c.height = hauteur;
                    c.sharedMaterial = matiere;
                }

                for (int i = 0; i < aRetirer.Count; i++)
                {
                    if (i % 500 == 0) EditorUtility.DisplayProgressBar("Sapins en arbres du terrain", $"Retrait des objets : {i} / {aRetirer.Count}", i / (float)aRetirer.Count);
                    UnityEngine.Object.DestroyImmediate(aRetirer[i]);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            string bilanFeuilles = ConstructeurScene.CarteFeuillesAutomne();
            Debug.Log($"Sapins : {aRetirer.Count} passés en arbres du terrain ({string.Join(", ", terrains.Where(t => nouveaux[t].Count > 0).Select(t => $"{t.name} : {nouveaux[t].Count}"))}), " +
                      $"{capsules.Count} capsules de tronc. Restés en objets : {inactifs} cachés, {penches} penchés, " +
                      $"{horsTerrain} hors des terrains, {dansUnPrefab} dans un autre prefab. Copie d'avant : {dossier}/. {bilanFeuilles} " +
                      "ENREGISTRER LA SCÈNE (Ctrl+S) pour que le Play aille plus vite.");
        }

        [OutilRanch("Ranch/Carte/Sapins : remettre en objets (annuler le passage au terrain)")]
        static void Remettre()
        {
            if (ConstructeurScene.RefuserSiArbresZoneEnSerie("Sapins : remettre en objets")) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Sapins : sortir du mode Play d'abord."); return; }
            if (!File.Exists(FichierDernier)) { Debug.LogError("Sapins : aucun passage au terrain enregistré."); return; }
            string dossier = File.ReadAllText(FichierDernier).Trim();
            string json = Path.Combine(dossier, "sapins.json");
            if (!File.Exists(json)) { Debug.LogError($"Sapins : relevé introuvable ({json})."); return; }
            var releve = JsonUtility.FromJson<Releve>(File.ReadAllText(json));
            if (!EditorUtility.DisplayDialog("Remettre les sapins en objets", $"{releve.sapins.Count} sapins vont redevenir des objets, à leur place d'avant ; " +
                                             "les arbres du terrain et les capsules ajoutés sont retirés.", "Remettre", "Annuler")) return;
            var scene = EditorSceneManager.GetActiveScene();
            var prefabsAjoutes = new HashSet<GameObject>(releve.prototypes.Select(AssetDatabase.LoadAssetAtPath<GameObject>).Where(p => p));

            // les arbres du terrain ajoutés (et leurs sortes) retirés, les autres gardés
            foreach (var t in Terrain.activeTerrains.Where(t => t && t.gameObject.scene == scene && t.terrainData))
            {
                var d = t.terrainData;
                var anciens = d.treePrototypes;
                var gardes = new List<TreePrototype>();
                var nouvelIndex = new int[anciens.Length];
                for (int i = 0; i < anciens.Length; i++)
                {
                    if (prefabsAjoutes.Contains(anciens[i].prefab)) { nouvelIndex[i] = -1; continue; }
                    nouvelIndex[i] = gardes.Count;
                    gardes.Add(anciens[i]);
                }
                if (gardes.Count == anciens.Length) continue;
                var arbres = new List<TreeInstance>();
                foreach (var a in d.treeInstances)
                {
                    int n = nouvelIndex[a.prototypeIndex];
                    if (n < 0) continue;
                    var copie = a;
                    copie.prototypeIndex = n;
                    arbres.Add(copie);
                }
                d.treeInstances = arbres.ToArray();
                d.treePrototypes = gardes.ToArray();
                t.Flush();
                EditorUtility.SetDirty(d);
            }
            var collisions = GameObject.Find(RacineCollisions);
            if (collisions) UnityEngine.Object.DestroyImmediate(collisions);

            try
            {
                var parents = new Dictionary<string, Transform>();
                for (int i = 0; i < releve.sapins.Count; i++)
                {
                    if (i % 500 == 0) EditorUtility.DisplayProgressBar("Remettre les sapins en objets", $"{i} / {releve.sapins.Count}", i / (float)releve.sapins.Count);
                    var s = releve.sapins[i];
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(s.prefab);
                    if (!prefab) continue;
                    if (!parents.TryGetValue(s.parent ?? "", out var parent)) parents[s.parent ?? ""] = parent = TrouverOuCreer(s.parent);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
                    go.transform.SetParent(parent, false);
                    go.transform.SetLocalPositionAndRotation(s.position, s.rotation);
                    go.transform.localScale = s.echelle;
                    go.name = s.nom;
                    go.layer = s.couche;
                    go.isStatic = s.statique;
                    if (parent && s.rang < parent.childCount) go.transform.SetSiblingIndex(s.rang);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            ConstructeurScene.CarteFeuillesAutomne();
            Debug.Log($"Sapins : {releve.sapins.Count} remis en objets (relevé {dossier}). Enregistrer la scène (Ctrl+S).");
        }

        // Un sapin posé : la racine d'une instance d'un prefab Sapin_… du dossier des arbres (pas un prefab « arbre du terrain »).
        internal static bool EstSapin(GameObject go)
        {
            if (!PrefabUtility.IsAnyPrefabInstanceRoot(go)) return false;
            string chemin = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
            return !string.IsNullOrEmpty(chemin) && chemin.StartsWith(DossierSapins) && !chemin.StartsWith(DossierPrototypes)
                   && Path.GetFileName(chemin).StartsWith("Sapin_") && PrefabUtility.GetNearestPrefabInstanceRoot(go) == go;
        }

        static Terrain TerrainSous(List<Terrain> terrains, Vector3 p)
        {
            foreach (var t in terrains)
            {
                Vector3 o = t.transform.position, s = t.terrainData.size;
                if (p.x >= o.x && p.x <= o.x + s.x && p.z >= o.z && p.z <= o.z + s.z) return t;
            }
            return null;
        }

        static (int, int) CleDe(Vector3 p) => (Mathf.FloorToInt(p.x / CarreCollisions), Mathf.FloorToInt(p.z / CarreCollisions));

        // Le prefab « arbre du terrain » d'une sorte de sapin : fait une fois (jamais écrasé ensuite).
        static GameObject Prototype(GameObject source)
        {
            string chemin = $"{DossierPrototypes}/{source.name}_Terrain.prefab";
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (deja) return deja;
            Directory.CreateDirectory(DossierPrototypes);
            var copie = (GameObject)PrefabUtility.InstantiatePrefab(source);
            try
            {
                PrefabUtility.UnpackPrefabInstance(copie, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                copie.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                copie.transform.localScale = Vector3.one;
                var principal = copie.GetComponent<LODGroup>();
                if (!principal)
                {
                    Debug.LogError($"Sapins : {source.name} n'a pas de niveaux de détail (LODGroup) sur sa racine : il reste en objets.", source);
                    return null;
                }
                var niveaux = principal.GetLODs();
                // les autres groupes (la couche de neige) rangés dans les niveaux du sapin
                foreach (var autre in copie.GetComponentsInChildren<LODGroup>(true))
                {
                    if (autre == principal) continue;
                    var siens = autre.GetLODs();
                    for (int i = 0; i < siens.Length; i++)
                    {
                        int n = Mathf.Min(i, niveaux.Length - 1);
                        niveaux[n].renderers = niveaux[n].renderers.Concat(siens[i].renderers.Where(r => r)).ToArray();
                    }
                    UnityEngine.Object.DestroyImmediate(autre);
                }
                principal.SetLODs(niveaux);
                // un arbre du terrain : seulement de quoi le dessiner (ses collisions sont des capsules à part)
                foreach (var c in copie.GetComponentsInChildren<Component>(true))
                    if (c && !(c is Transform || c is MeshFilter || c is MeshRenderer || c is LODGroup)) UnityEngine.Object.DestroyImmediate(c);
                foreach (var r in copie.GetComponentsInChildren<Renderer>(true)) r.gameObject.SetActive(true);
                var prefab = PrefabUtility.SaveAsPrefabAsset(copie, chemin);
                Debug.Log($"Sapins : prefab d'arbre du terrain créé : {chemin}.", prefab);
                return prefab;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(copie);
            }
        }

        static string Chemin(Transform t)
        {
            if (!t) return "";
            var noms = new List<string>();
            for (; t; t = t.parent) noms.Insert(0, t.name);
            return string.Join("/", noms);
        }

        static Transform TrouverOuCreer(string chemin)
        {
            if (string.IsNullOrEmpty(chemin)) return null;
            Transform courant = null;
            foreach (var nom in chemin.Split('/'))
            {
                Transform suivant = null;
                if (courant) suivant = courant.Find(nom);
                else foreach (var r in EditorSceneManager.GetActiveScene().GetRootGameObjects()) if (r.name == nom) { suivant = r.transform; break; }
                if (!suivant)
                {
                    suivant = new GameObject(nom).transform;
                    suivant.SetParent(courant, false);
                }
                courant = suivant;
            }
            return courant;
        }
    }
}

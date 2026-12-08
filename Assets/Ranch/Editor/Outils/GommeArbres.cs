using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // La GOMME À ARBRES (2026-11-12, Benjamin : « pourquoi je ne peux pas enlever les arbres du désert à la main ? » — les sapins sont des
    // arbres du terrain depuis le 2026-11-10, on ne peut pas les sélectionner, et la gomme du terrain ne marchait pas chez lui).
    // « Ranch > Carte > Gomme à arbres » ouvre une petite fenêtre ; tant qu'elle est ouverte, dans la vue Scene un cercle rouge suit la
    // souris sur le sol : clic ou glisser = tout ce qui est dans le cercle part :
    //  - les arbres du terrain, sur TOUS les terrains de la scène ;
    //  - leurs capsules de collision (« Arbres du terrain (collisions) ») ;
    //  - les sapins restés en objets.
    // Ctrl+Z défait chaque coup de gomme. Avant le premier coup, une COPIE des données de chaque terrain touché va dans
    // Sauvegardes/GommeArbres_<date>/ (fichier enregistré sur le disque). En fermant (« Terminer ») : les feuilles mortes au sol sont
    // recalculées d'après les arbres qui restent. Alt + clic tourne la vue comme d'habitude.
    public class GommeArbres : EditorWindow
    {
        const string RacineCollisions = "Arbres du terrain (collisions)";
        float rayon = 8f;
        int effaces;
        string dossierCopie;
        readonly HashSet<TerrainData> copies = new HashSet<TerrainData>();
        List<GameObject> sapinsObjets;
        Vector3? sousLaSouris;

        [OutilRanch("Ranch/Carte/Gomme à arbres")]
        static void Ouvrir()
        {
            if (ConstructeurScene.RefuserSiArbresZoneEnSerie("Gomme à arbres")) return;
            var f = GetWindow<GommeArbres>(true, "Gomme à arbres");
            f.minSize = new Vector2(260f, 110f);
            f.Show();
        }

        void OnEnable()
        {
            rayon = EditorPrefs.GetFloat("Ranch.GommeArbres.Rayon", 8f);
            SceneView.duringSceneGui += Dessiner;
            sapinsObjets = null;
        }

        void OnDisable()
        {
            SceneView.duringSceneGui -= Dessiner;
            EditorPrefs.SetFloat("Ranch.GommeArbres.Rayon", rayon);
            if (effaces > 0)
            {
                string bilan = ConstructeurScene.CarteFeuillesAutomne();
                Debug.Log($"Gomme à arbres : {effaces} arbre(s) retiré(s). {bilan} Enregistre la scène (Ctrl+S).");
            }
            SceneView.RepaintAll();
        }

        void OnGUI()
        {
            rayon = EditorGUILayout.Slider("Taille du cercle (m)", rayon, 1f, 60f);
            EditorGUILayout.LabelField($"Arbres retirés : {effaces}");
            if (GUILayout.Button("Terminer")) Close();
        }

        void Dessiner(SceneView vue)
        {
            var e = Event.current;
            if (e.alt) return;   // Alt : la vue tourne
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));

            if (e.type == EventType.MouseMove || e.type == EventType.MouseDrag || e.type == EventType.MouseDown)
            {
                sousLaSouris = PointDuSol(HandleUtility.GUIPointToWorldRay(e.mousePosition));
                vue.Repaint();
            }
            if (sousLaSouris.HasValue && e.type == EventType.Repaint)
            {
                Handles.color = new Color(1f, 0.25f, 0.2f, 0.9f);
                Handles.DrawWireDisc(sousLaSouris.Value, Vector3.up, rayon, 3f);
                Handles.color = new Color(1f, 0.25f, 0.2f, 0.15f);
                Handles.DrawSolidDisc(sousLaSouris.Value, Vector3.up, rayon);
            }
            if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && sousLaSouris.HasValue)
            {
                if (e.type == EventType.MouseDown) Undo.IncrementCurrentGroup();
                Gommer(sousLaSouris.Value);
                e.Use();
                Repaint();
            }
        }

        static Vector3? PointDuSol(Ray rayonVue)
        {
            float meilleur = float.MaxValue;
            Vector3? point = null;
            foreach (var t in Terrain.activeTerrains)
            {
                var c = t ? t.GetComponent<TerrainCollider>() : null;
                if (c && c.Raycast(rayonVue, out var touche, 100000f) && touche.distance < meilleur) { meilleur = touche.distance; point = touche.point; }
            }
            if (!point.HasValue && Physics.Raycast(rayonVue, out var autre, 100000f)) point = autre.point;
            return point;
        }

        void Gommer(Vector3 centre)
        {
            float r2 = rayon * rayon;
            bool Dedans(Vector3 p) => (p.x - centre.x) * (p.x - centre.x) + (p.z - centre.z) * (p.z - centre.z) <= r2;

            // les arbres du terrain
            foreach (var t in Terrain.activeTerrains)
            {
                var d = t ? t.terrainData : null;
                if (!d) continue;
                Vector3 o = t.GetPosition(), taille = d.size;
                var arbres = d.treeInstances;
                var gardes = new List<TreeInstance>(arbres.Length);
                foreach (var a in arbres)
                {
                    var p = new Vector3(o.x + a.position.x * taille.x, 0f, o.z + a.position.z * taille.z);
                    if (!Dedans(p)) gardes.Add(a);
                }
                if (gardes.Count == arbres.Length) continue;
                Copier(t);
                Undo.RegisterCompleteObjectUndo(d, "Gomme à arbres");
                d.treeInstances = gardes.ToArray();
                t.Flush();
                EditorUtility.SetDirty(d);
                effaces += arbres.Length - gardes.Count;
            }

            // leurs capsules de collision
            var collisions = GameObject.Find(RacineCollisions);
            if (collisions)
                foreach (var c in collisions.GetComponentsInChildren<CapsuleCollider>(true))
                    if (Dedans(c.transform.TransformPoint(c.center))) Undo.DestroyObjectImmediate(c);

            // les sapins restés en objets
            if (sapinsObjets == null)
            {
                sapinsObjets = new List<GameObject>();
                foreach (var tr in FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    if (SapinsEnArbresTerrain.EstSapin(tr.gameObject)) sapinsObjets.Add(tr.gameObject);
            }
            for (int i = sapinsObjets.Count - 1; i >= 0; i--)
            {
                var go = sapinsObjets[i];
                if (!go) { sapinsObjets.RemoveAt(i); continue; }
                if (!Dedans(go.transform.position)) continue;
                Undo.DestroyObjectImmediate(go);
                sapinsObjets.RemoveAt(i);
                effaces++;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        }

        // Une copie des données du terrain (le fichier sur le disque) avant son premier coup de gomme.
        void Copier(Terrain t)
        {
            if (!copies.Add(t.terrainData)) return;
            string chemin = AssetDatabase.GetAssetPath(t.terrainData);
            if (string.IsNullOrEmpty(chemin) || !File.Exists(chemin)) return;
            dossierCopie ??= $"Sauvegardes/GommeArbres_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
            Directory.CreateDirectory(dossierCopie);
            File.Copy(chemin, Path.Combine(dossierCopie, t.name + "_" + Path.GetFileName(chemin)), true);
            Debug.Log($"Gomme à arbres : copie des données du terrain {t.name} dans {dossierCopie}/.");
        }
    }
}

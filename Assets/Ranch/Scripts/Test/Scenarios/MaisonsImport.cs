#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Tests
{
    // L'export Blender -> Unity des maisons et du mobilier (Docs/Maisons.md) : chaque FBX de Modeles/Maisons et Modeles/Mobilier importé
    // avec ses LOD, ses collisions (UCX_ -> MeshCollider convexe), le matériau M_Ranch (et M_Ranch_Verre), les couleurs de sommets et les
    // UV de zone (UV2, UV3) ; un prefab au même chemin sous Prefabs avec CouleursPersonnalisables. Puis quelques pièces posées dans une
    // arène, photographiées avec la palette par défaut (bois délavé) puis recolorées (bois de grange, porte sombre, couverture bleue).
    public class MaisonsImport : Scenario
    {
        public override string Description => "maisons et mobilier de Blender : import (LOD, collisions, matériau, zones), prefabs, rendu et palette";
        public override float DureeMax => 40f;

        static readonly string[] Dossiers = { "Assets/Ranch/Modeles/Maisons", "Assets/Ranch/Modeles/Mobilier" };

        public override IEnumerator Jouer(Banc banc)
        {
            var modeles = AssetDatabase.FindAssets("t:Model", Dossiers).Select(AssetDatabase.GUIDToAssetPath)
                                       .Where(c => c.EndsWith(".fbx", System.StringComparison.OrdinalIgnoreCase)).Distinct().ToList();
            banc.Note($"{modeles.Count} modèles");
            var defauts = new Dictionary<string, List<string>>();
            void Defaut(string quoi, string nom) { if (!defauts.TryGetValue(quoi, out var l)) defauts[quoi] = l = new List<string>(); l.Add(nom); }
            foreach (var chemin in modeles)
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                string nom = Path.GetFileNameWithoutExtension(chemin);
                if (!go) { Defaut("non chargé", nom); continue; }
                var groupes = go.GetComponentsInChildren<LODGroup>(true);
                if (groupes.Length == 0 || groupes.Any(g => g.lodCount < 3)) Defaut("LOD manquants", nom);
                var cols = go.GetComponentsInChildren<MeshCollider>(true);
                if (cols.Length == 0 && !nom.StartsWith("Vitres_")) Defaut("sans collision", nom);
                if (cols.Any(c => !c.convex || c.GetComponent<Renderer>())) Defaut("collision visible ou non convexe", nom);
                foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = r.sharedMaterials;
                    if (mats.Length == 0 || !mats[0] || mats[0].shader.name != "Ranch/Personnalisable" ||
                        mats.Skip(1).Any(m => !m || m.shader.name != "Ranch/Verre")) { Defaut("mauvais matériau", nom); break; }
                }
                foreach (var f in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    // les maillages ne sont pas lisibles (bon réglage pour le jeu, et le mode Play refuse de les lire) : on vérifie que les
                    // attributs existent ; les valeurs des zones sont contrôlées dans Blender avant l'export (audit_export.py)
                    var me = f.sharedMesh;
                    if (!me.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord2) ||
                        !me.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord3) ||
                        !me.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.Color)) { Defaut("sans zones ou couleurs", nom + "/" + f.name); break; }
                }
                string prefab = Path.ChangeExtension(chemin.Replace("Assets/Ranch/Modeles/", "Assets/Ranch/Prefabs/"), ".prefab").Replace('\\', '/');
                var p = AssetDatabase.LoadAssetAtPath<GameObject>(prefab);
                if (!p) Defaut("sans prefab", nom);
                else if (!p.GetComponent<CouleursPersonnalisables>()) Defaut("prefab sans CouleursPersonnalisables", nom);
            }
            foreach (var kv in defauts) banc.Note($"{kv.Key} ({kv.Value.Count}) : {string.Join(", ", kv.Value.Take(12))}");
            banc.Verifier(modeles.Count == 106, $"106 modèles importés ({modeles.Count})");
            foreach (var quoi in new[] { "non chargé", "LOD manquants", "sans collision", "collision visible ou non convexe", "mauvais matériau",
                                         "sans zones ou couleurs", "sans prefab", "prefab sans CouleursPersonnalisables" })
                banc.Verifier(!defauts.ContainsKey(quoi), $"aucun modèle {quoi}");

            // rendu : un bout de façade de la grande maison, la porte d'entrée, le lit, une armoire, le lustre
            Vector3 o = Banc.Arene;
            banc.Sol(60f, o);
            var poses = new List<GameObject>();
            GameObject P(string chemin, Vector3 decalage, float cap = 0f)
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>(chemin) ? banc.Poser(chemin, o + decalage, cap) : null;
                if (g) poses.Add(g); else banc.Note("absent : " + chemin);
                return g;
            }
            const string M = "Assets/Ranch/Prefabs/Maisons/", B = "Assets/Ranch/Prefabs/Mobilier/";
            P(M + "GrandeMaison/Murs/MurV_Plein_2m.prefab", new Vector3(0f, 0f, 0f));
            P(M + "Portes/Vitree/MurV_Porte_Vitree_2m.prefab", new Vector3(2f, 0f, 0f));
            P(M + "Portes/Vitree/Vitres_Vitree.prefab", new Vector3(2f, 0f, 0f));
            P(M + "GrandeMaison/Murs/MurV_Fenetre_2m.prefab", new Vector3(4f, 0f, 0f));
            P(B + "Chambre/Lit_Simple.prefab", new Vector3(1.2f, 0f, -3.2f));
            P(B + "Rangement/Armoire_Moyenne.prefab", new Vector3(3.6f, 0f, -3.2f));
            P(B + "Luminaires/Interieur/Lustre_Roue.prefab", new Vector3(5.6f, 2.6f, -3.0f));
            P(B + "Luminaires/Exterieur/Applique_Lanterne.prefab", new Vector3(-0.8f, 1.7f, -0.2f));
            banc.Camera("devant", o + new Vector3(2.5f, 2.2f, -9f), o + new Vector3(2.5f, 1.1f, -1f), 50f);
            banc.Camera("derriere", o + new Vector3(2.5f, 2.2f, 7f), o + new Vector3(2.5f, 1.1f, 0f), 50f);
            yield return banc.Attendre(0.5f);
            banc.Capturer("palette_defaut");

            var grange = new[] { new Color(0.779f, 0.587f, 0.427f), new Color(0.717f, 0.480f, 0.322f), new Color(0.632f, 0.403f, 0.264f),
                                 new Color(0.552f, 0.339f, 0.226f), new Color(0.507f, 0.302f, 0.197f) };
            int recolores = 0;
            foreach (var c in poses.Select(g => g.GetComponent<CouleursPersonnalisables>()).Where(c => c))
            {
                c.Choisir(CouleursPersonnalisables.Zone.Murs, grange);
                c.Choisir(CouleursPersonnalisables.Zone.Encadrements, grange);
                c.Choisir(CouleursPersonnalisables.Zone.Porte, new Color(0.25f, 0.19f, 0.15f), new Color(0.40f, 0.29f, 0.21f));
                c.Choisir(CouleursPersonnalisables.Zone.Tissu, new Color(0.22f, 0.32f, 0.50f), new Color(0.80f, 0.76f, 0.62f), new Color(0.88f, 0.85f, 0.72f));
                recolores++;
            }
            banc.Verifier(recolores == poses.Count && poses.Count == 8, $"8 pièces posées et recolorées ({recolores}/{poses.Count})");
            yield return banc.Attendre(0.5f);
            banc.Capturer("palette_grange");
        }
    }
}
#endif

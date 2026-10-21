using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Cartographe.Editeur
{
    // Le catalogue des prefabs : nom, chemin, dossier et emprise (m) de chacun, dans Assets/Cartographe/catalogue.json.
    // Claude le lit pour savoir avec quoi construire et pour ne pas faire se chevaucher les bâtiments.
    public static class CatalogueCartographe
    {
        public static string Ecrire(string[] dossiers)
        {
            var valides = new List<string>();
            foreach (var d in dossiers ?? new string[0]) if (AssetDatabase.IsValidFolder(d)) valides.Add(d);
            var guids = AssetDatabase.FindAssets("t:Prefab", valides.Count > 0 ? valides.ToArray() : new[] { "Assets" });
            var liste = new List<PrefabJson>();
            foreach (var guid in guids)
            {
                string chemin = AssetDatabase.GUIDToAssetPath(guid);
                if (chemin.StartsWith(Dossiers.Racine + "/")) continue;
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
                if (!prefab) continue;
                var fiche = new PrefabJson
                {
                    nom = Path.GetFileNameWithoutExtension(chemin), chemin = chemin,
                    dossier = Path.GetFileName(Path.GetDirectoryName(chemin) ?? ""),
                };
                if (Emprise(prefab, out var emprise))
                {
                    fiche.largeur = Arrondi(emprise.size.x);
                    fiche.hauteur = Arrondi(emprise.size.y);
                    fiche.profondeur = Arrondi(emprise.size.z);
                    fiche.centreX = Arrondi(emprise.center.x);
                    fiche.centreY = Arrondi(emprise.center.y);
                    fiche.centreZ = Arrondi(emprise.center.z);
                }
                liste.Add(fiche);
            }
            liste.Sort((a, b) => string.CompareOrdinal(a.chemin, b.chemin));
            var catalogue = new CatalogueJson
            {
                date = DateTime.Now.ToString("yyyy-MM-dd HH:mm"), dossiers = valides.ToArray(), prefabs = liste.ToArray(),
            };
            Dossiers.Creer(Dossiers.Racine);
            File.WriteAllText(Dossiers.Catalogue, JsonUtility.ToJson(catalogue, true));
            AssetDatabase.ImportAsset(Dossiers.Catalogue);
            return Dossiers.Catalogue;
        }

        static float Arrondi(float v) => Mathf.Round(v * 100f) / 100f;

        // L'emprise des formes visibles, par rapport au pivot du prefab (sa racine n'est en général ni tournée ni mise à l'échelle).
        static bool Emprise(GameObject prefab, out Bounds emprise)
        {
            emprise = default;
            bool premier = true;
            foreach (var rendu in prefab.GetComponentsInChildren<Renderer>(true))
            {
                if (rendu is ParticleSystemRenderer || rendu is TrailRenderer || rendu is LineRenderer) continue;
                var bornes = rendu.bounds;
                if (premier) { emprise = bornes; premier = false; }
                else emprise.Encapsulate(bornes);
            }
            if (premier) return false;
            emprise.center -= prefab.transform.position;
            return true;
        }
    }
}

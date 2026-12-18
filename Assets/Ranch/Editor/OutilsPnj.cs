using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les PNJ qui tiennent un commerce : leur rôle (VendeurMenu, MarchandFoin, VenteParcelle, Acheteur), leurs
    // horaires (HorairesOuverture) et leur étal sont sur LEUR prefab ; seuls les liens vers la scène (menu,
    // argent, tas…) sont faits sur l'instance. Un prefab qui les a déjà n'est jamais modifié (ce sont tes réglages).
    public static partial class ConstructeurScene
    {
        static readonly System.Type[] RolesCommerce =
            { typeof(VendeurMenu), typeof(MarchandFoin), typeof(VenteParcelle), typeof(Acheteur), typeof(HorairesOuverture) };

        // Le rôle T du PNJ (instance de son prefab) : pris sur le prefab, ou ajouté au prefab s'il n'y est pas
        // encore — « reglerSurPrefab » règle alors ses valeurs de départ, sur le prefab.
        static T RoleDuPnj<T>(GameObject pnj, System.Action<T> reglerSurPrefab = null) where T : Component
        {
            var role = pnj.GetComponent<T>();
            if (role) return role;
            AjouterAuPrefab(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(pnj), typeof(T), null,
                ajoute => reglerSurPrefab?.Invoke((T)ajoute));
            PrefabUtility.MergePrefabInstance(pnj);
            return pnj.GetComponent<T>();
        }

        // Ajoute le composant « type » à la racine du prefab (s'il ne l'a pas) : avec les valeurs de « modele »
        // sauf ses liens vers la scène, puis « regler ».
        static void AjouterAuPrefab(string cheminPrefab, System.Type type, Component modele, System.Action<Component> regler = null)
        {
            ModifierPrefab(cheminPrefab, contenu =>
            {
                if (contenu.GetComponent(type)) return false;
                var ajoute = contenu.AddComponent(type);
                if (modele)
                {
                    EditorUtility.CopySerialized(modele, ajoute);
                    var so = new SerializedObject(ajoute);
                    var p = so.GetIterator();
                    while (p.Next(true))
                        if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue
                            && !EditorUtility.IsPersistent(p.objectReferenceValue))
                            p.objectReferenceValue = null;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                regler?.Invoke(ajoute);
                return true;
            });
        }

        // L'étal du PNJ, dans son prefab (ajouté au prefab s'il n'en a pas). « m » ne sert qu'à le construire.
        static void EtalDuPnj(Materiaux m, GameObject pnj)
        {
            if (pnj.transform.Find("Etal")) return;
            ModifierPrefab(PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(pnj), contenu =>
            {
                if (contenu.transform.Find("Etal")) return false;
                ConstruireEtal(m, contenu.transform);
                return true;
            });
            PrefabUtility.MergePrefabInstance(pnj);
        }

        // Recopie sur « cible » les valeurs de « source » que quelqu'un a réglées (différentes des valeurs par
        // défaut du composant) et qui diffèrent de la cible. Une valeur jamais réglée laisse celle de la cible
        // (le prefab) : on ne transforme pas tes réglages du prefab en modifications locales.
        static void CopierValeursReglees(Component source, Component cible)
        {
            var defauts = new GameObject("Defauts") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var objetDefauts = new SerializedObject(defauts.AddComponent(source.GetType()));
                var objetCible = new SerializedObject(cible);
                var p = new SerializedObject(source).GetIterator();
                p.NextVisible(true); // m_Script
                while (p.NextVisible(false))
                {
                    var defaut = objetDefauts.FindProperty(p.propertyPath);
                    if (defaut != null && SerializedProperty.DataEquals(p, defaut)) continue;
                    var correspondante = objetCible.FindProperty(p.propertyPath);
                    if (correspondante != null && !SerializedProperty.DataEquals(p, correspondante))
                        objetCible.CopyFromSerializedProperty(p);
                }
                objetCible.ApplyModifiedPropertiesWithoutUndo();
            }
            finally
            {
                Object.DestroyImmediate(defauts);
            }
        }

        // Tout ce qui, dans la scène ouverte, pointait vers « ancien » pointe vers « nouveau ». Comparé par
        // identifiant : une référence vide n'est jamais prise pour « ancien », même détruit.
        static void Rediriger(Object ancien, Object nouveau)
        {
            int id = ancien.GetInstanceID();
            foreach (var c in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!c || c == ancien) continue;
                var so = new SerializedObject(c);
                var p = so.GetIterator();
                bool change = false;
                while (p.Next(true))
                    if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceInstanceIDValue == id)
                    {
                        p.objectReferenceValue = nouveau;
                        change = true;
                    }
                if (change) so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // Les commerçants de la scène ouverte qui n'ont pas d'horaires les reçoivent : sur leur prefab s'ils en
        // viennent, sinon sur l'objet de la scène. Des horaires déjà posés ne sont jamais touchés.
        static List<string> DonnerHorairesAuxCommercants()
        {
            var commercants = new List<Component>();
            commercants.AddRange(Object.FindObjectsByType<Acheteur>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            commercants.AddRange(Object.FindObjectsByType<VendeurMenu>(FindObjectsInactive.Include, FindObjectsSortMode.None));
            commercants.AddRange(Object.FindObjectsByType<VenteParcelle>(FindObjectsInactive.Include, FindObjectsSortMode.None));

            var ajouts = new List<string>();
            foreach (var commercant in commercants)
            {
                if (!commercant || commercant.GetComponentInParent<HorairesOuverture>(true)) continue;
                if (PrefabUtility.IsPartOfPrefabInstance(commercant) && !PrefabUtility.IsAddedComponentOverride(commercant))
                {
                    string cheminPrefab = AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(commercant));
                    ModifierPrefab(cheminPrefab, contenu =>
                    {
                        var dansPrefab = contenu.GetComponentInChildren(commercant.GetType(), true);
                        if (!dansPrefab || dansPrefab.GetComponentInParent<HorairesOuverture>(true)) return false;
                        dansPrefab.gameObject.AddComponent<HorairesOuverture>();
                        return true;
                    });
                    ajouts.Add($"horaires de {commercant.name} (sur le prefab {Path.GetFileNameWithoutExtension(cheminPrefab)})");
                }
                else
                {
                    commercant.gameObject.AddComponent<HorairesOuverture>();
                    ajouts.Add($"horaires de {commercant.name}");
                }
            }
            return ajouts;
        }

        // Un personnage d'essai (vrai : fiche au hasard, corps, dialogue de base) : Prefabs/NPC/PnjEssai_<cle> ; jamais écrasé.
        static GameObject PnjEssai(string cle, string nom, (string texte, string[] choix)[] phrases)
        {
            string chemin = $"Assets/Ranch/Prefabs/NPC/PnjEssai_{cle}.prefab";
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (deja) return deja;
            var fiche = FicheDeMarchand($"Assets/Ranch/CreatorPersonnages/Essai_{cle}.asset", nom,
                $"Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/Essai_{cle}.asset", $"Essai_{cle}", phrases);
            return PrefabDeMarchand(chemin, $"PnjEssai_{cle}", fiche, nom, contenu => null);
        }
    }
}

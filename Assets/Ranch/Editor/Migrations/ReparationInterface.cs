using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // Remet l'interface (et l'EventSystem) dans le bac à sable quand elle a été supprimée, sans reconstruire
    // la scène : un bac à sable neuf est généré à côté (jamais enregistré), on y prend ces objets, et on
    // rebranche les références dans les deux sens en retrouvant chaque objet par son chemin dans la hiérarchie.
    // Le reste de la scène (positions, réglages faits à la main) n'est pas touché. Une copie est gardée avant.
    public static partial class ConstructeurScene
    {
        static readonly string[] RacinesInterface = { "Interface", "EventSystem" };
        const string CopieAvantReparation = DossierGenere + "/BacASable_AvantReparation.unity";

        [MenuItem("Ranch/Migrations/Réparer l'interface du bac à sable")]
        public static void ReparerInterfaceBacASable()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant de réparer l'interface.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            var neuve = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Scene scene = default;
            try
            {
                RemplirBacASable();
                scene = EditorSceneManager.OpenScene(CheminBacASable, OpenSceneMode.Additive);
                Reparer(neuve, scene);
            }
            finally
            {
                // Quoi qu'il arrive, le bac à sable neuf (jamais enregistré) est refermé.
                if (neuve.isLoaded && scene.isLoaded) Fermer(neuve, scene);
            }
        }

        static void Reparer(Scene neuve, Scene scene)
        {

            var presentes = scene.GetRootGameObjects().Select(r => r.name).ToList();
            var aRemettre = neuve.GetRootGameObjects()
                .Where(r => RacinesInterface.Contains(r.name) && !presentes.Contains(r.name)).ToList();
            if (aRemettre.Count == 0)
            {
                Fermer(neuve, scene);
                Debug.Log("Ranch : le bac à sable a déjà son interface, rien à réparer.");
                return;
            }

            AssetDatabase.DeleteAsset(CopieAvantReparation);
            AssetDatabase.CopyAsset(CheminBacASable, CopieAvantReparation);

            bool Remise(GameObject go) => aRemettre.Any(r => go.transform.IsChildOf(r.transform));
            var cheminsScene = Chemins(scene);
            // (composant à régler, propriété, objet à y mettre, remplacer même si déjà rempli)
            var liaisons = new List<(Object cible, string propriete, Object valeur, bool remplacer)>();
            var introuvables = new List<string>();

            // Toutes les références qui traversent la frontière entre l'interface et le reste de la scène.
            foreach (var composant in neuve.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Component>(true)))
            {
                if (!composant || composant is Transform) continue;
                bool interne = Remise(composant.gameObject);
                Object cible = interne ? composant : Correspondant(composant, cheminsScene);
                if (!cible) continue;
                var propriete = new SerializedObject(composant).GetIterator();
                while (propriete.Next(true))
                {
                    if (propriete.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var valeur = propriete.objectReferenceValue;
                    var go = ObjetDeScene(valeur);
                    if (!go || go.scene != neuve || Remise(go) == interne) continue;
                    if (!interne)
                    {
                        // Un objet de la scène qui pointait vers l'interface : on le rebranche (s'il est vide).
                        liaisons.Add((cible, propriete.propertyPath, valeur, false));
                        continue;
                    }
                    // L'interface qui pointe vers un objet de la scène : on prend celui de ta scène.
                    var correspondant = Correspondant(valeur, cheminsScene);
                    if (correspondant) liaisons.Add((cible, propriete.propertyPath, correspondant, true));
                    else introuvables.Add($"{composant.GetType().Name}.{propriete.propertyPath} → {Chemin(go.transform)}");
                }
            }

            foreach (var racine in aRemettre) SceneManager.MoveGameObjectToScene(racine, scene);
            int faites = 0;
            foreach (var groupe in liaisons.GroupBy(l => l.cible))
            {
                var objet = new SerializedObject(groupe.Key);
                foreach (var (_, chemin, valeur, remplacer) in groupe)
                {
                    var p = objet.FindProperty(chemin);
                    if (p == null || (!remplacer && p.objectReferenceValue)) continue;
                    p.objectReferenceValue = valeur;
                    faites++;
                }
                objet.ApplyModifiedPropertiesWithoutUndo();
            }

            Fermer(neuve, scene);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                Debug.LogError($"Ranch : le bac à sable réparé n'a pas pu être enregistré (copie d'avant réparation : {CopieAvantReparation}).");
                return;
            }
            Debug.Log($"Ranch : interface remise dans le bac à sable ({string.Join(", ", aRemettre.Select(r => r.name))}), " +
                      $"{faites} références rebranchées. Copie d'avant réparation : {CopieAvantReparation}.");
            if (introuvables.Count > 0)
                Debug.LogWarning("Ranch : objets introuvables dans ta scène (déplacés dans la hiérarchie ou supprimés), " +
                                 "à rebrancher à la main :\n" + string.Join("\n", introuvables));
        }

        static void Fermer(Scene neuve, Scene garder)
        {
            SceneManager.SetActiveScene(garder);
            EditorSceneManager.CloseScene(neuve, true);
        }

        static GameObject ObjetDeScene(Object objet) =>
            objet is GameObject g ? g : objet is Component c ? c.gameObject : null;

        // Le même objet (ou composant) dans l'autre scène, retrouvé par son chemin dans la hiérarchie.
        static Object Correspondant(Object objet, Dictionary<string, GameObject> chemins)
        {
            var go = ObjetDeScene(objet);
            if (!go || !chemins.TryGetValue(Chemin(go.transform), out var cible)) return null;
            if (objet is GameObject) return cible;
            var type = objet.GetType();
            int rang = System.Array.IndexOf(go.GetComponents(type), objet);
            var composants = cible.GetComponents(type);
            return rang >= 0 && rang < composants.Length ? composants[rang] : null;
        }

        static Dictionary<string, GameObject> Chemins(Scene scene)
        {
            var chemins = new Dictionary<string, GameObject>();
            foreach (var racine in scene.GetRootGameObjects())
                foreach (var t in racine.GetComponentsInChildren<Transform>(true))
                    chemins[Chemin(t)] = t.gameObject;
            return chemins;
        }

        // « Parent#0/Enfant#1 » : le nom, et le rang parmi les frères du même nom.
        static string Chemin(Transform t)
        {
            int rang = 0;
            if (t.parent)
            {
                for (int i = 0; i < t.GetSiblingIndex(); i++)
                    if (t.parent.GetChild(i).name == t.name) rang++;
                return $"{Chemin(t.parent)}/{t.name}#{rang}";
            }
            foreach (var racine in t.gameObject.scene.GetRootGameObjects())
            {
                if (racine.transform == t) break;
                if (racine.name == t.name) rang++;
            }
            return $"{t.name}#{rang}";
        }
    }
}

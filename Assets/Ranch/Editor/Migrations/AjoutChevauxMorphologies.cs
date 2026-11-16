using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (relançable, scène ouverte : le bac à sable) : des chevaux pour essayer les morphologies et les spécialisations en jeu (2026-11-02,
    // Docs/Chevaux.md « Morphologies » et « Stats ») : « Cheval sans spécialisation », « Cheval Athlétique » (Compétition), « Cheval Équilibré »
    // (Particulier), « Cheval Robuste » (Centre équestre), côte à côte dans la carrière, chacun avec son `MorphologieCheval` (et `StatsCheval` pour le
    // Particulier) réglé, élevés pour être montés tout de suite. Un cheval déjà là n'est pas reposé (il est seulement élevé et spécialisé s'il ne l'est
    // pas). La scène est marquée modifiée, pas enregistrée.
    public static partial class ConstructeurScene
    {
        // Dans le repère de la carrière (x le long, z en travers, entrée au sud) : entre le cavaletti (x -9) et le vertical (x 9), au nord du
        // cheval de la carrière (z -5), tournés vers +x : on les voit de profil depuis l'entrée.
        static readonly (string nom, float athletique, float robuste, float particulier, Vector3 place)[] ChevauxMorphologies =
        {
            ("Cheval sans spécialisation", 0f, 0f, 0f, new Vector3(0f, 0.05f, 0f)),
            ("Cheval Athlétique", 1f, 0f, 0f, new Vector3(0f, 0.05f, 2.5f)),
            ("Cheval Équilibré", 0f, 0f, 1f, new Vector3(0f, 0.05f, 5f)),
            ("Cheval Robuste", 0f, 1f, 0f, new Vector3(0f, 0.05f, 7.5f)),
        };

        [OutilRanch("Ranch/Migrations/Chevaux : trois morphologies à essayer (bac à sable)")]
        public static void PoserChevauxMorphologies()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            var carriere = TrouverDansScene(t => t.name == PrefabCarriere);
            if (!carriere)
            {
                Debug.LogWarning("Ranch : pas de carrière dans la scène ouverte : ouvre le bac à sable (ou lance « Carrière et cheval (bac à sable) »).");
                return;
            }
            var faits = new List<string>();
            foreach (var (nom, athletique, robuste, particulier, place) in ChevauxMorphologies)
            {
                var deja = TrouverDansScene(t => t.name == nom);
                if (deja)
                {
                    bool change = false;
                    change |= Specialiser(deja.gameObject, particulier);
                    if (change) faits.Add(nom + " (élevé, spécialisé)");
                    continue;
                }
                var cheval = InstancierPrefab(PrefabCheval, ConstruireModeleChevalMonte, carriere.TransformPoint(place),
                    carriere.rotation * Quaternion.LookRotation(Vector3.right), DossierChevaux);
                cheval.name = nom;
                var morpho = cheval.gameObject.AddComponent<MorphologieCheval>();
                morpho.Regler(athletique, robuste);
                EditorUtility.SetDirty(morpho);
                Specialiser(cheval.gameObject, particulier);
                Undo.RegisterCreatedObjectUndo(cheval.gameObject, "Chevaux des morphologies");
                faits.Add(nom);
            }
            if (faits.Count > 0) EditorSceneManager.MarkSceneDirty(carriere.gameObject.scene);
            Debug.Log(faits.Count > 0
                ? $"Ranch : chevaux d'essai : {string.Join(", ", faits)}. Enregistre la scène pour les garder."
                : "Ranch : les chevaux des morphologies sont déjà dans la scène.");
        }

        // La progression vers Particulier (StatsCheval.versParticulier) : seulement pour le cheval Particulier (les autres n'ont pas besoin du composant).
        static bool Specialiser(GameObject cheval, float particulier)
        {
            if (particulier <= 0f) return false;
            var stats = cheval.GetComponent<StatsCheval>();
            if (!stats) stats = Undo.AddComponent<StatsCheval>(cheval);
            var so = new SerializedObject(stats);
            var p = so.FindProperty("versParticulier");
            if (Mathf.Approximately(p.floatValue, particulier)) return false;
            p.floatValue = particulier;
            so.ApplyModifiedProperties();
            return true;
        }
    }
}

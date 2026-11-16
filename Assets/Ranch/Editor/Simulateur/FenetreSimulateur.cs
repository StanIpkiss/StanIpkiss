using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur.Simulation
{
    // « Ranch > Simulateur d'économie » : règle le départ, la durée des gestes et les stratégies, puis joue des dizaines
    // de parties avec les vraies valeurs du jeu (relues à chaque lancement). Les résultats vont dans
    // Simulations/<date>/ à la racine du projet (hors des Assets) : resume.md et des CSV pour un tableur.
    public class FenetreSimulateur : EditorWindow
    {
        const string CheminParametres = "Assets/Ranch/Editor/Simulateur/ParametresSimulateur.asset";

        ParametresSimulateur parametres;
        Editor editeur;
        Vector2 defilementReglages, defilementResume;
        string resume, dossier;
        readonly List<string> manques = new List<string>();

        [OutilRanch("Ranch/Simulateur d'économie")]
        static void Ouvrir() => GetWindow<FenetreSimulateur>("Simulateur d'économie");

        void OnEnable()
        {
            parametres = AssetDatabase.LoadAssetAtPath<ParametresSimulateur>(CheminParametres);
        }

        void OnDisable()
        {
            if (editeur) DestroyImmediate(editeur);
        }

        void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "Joue des parties sans toi : les poules, les bœufs et l'argent suivent les vraies valeurs du jeu (réglages, prefabs, " +
                "nourritures, relus à chaque lancement) ; chaque geste du joueur prend la durée réglée ci-dessous. Chaque stratégie " +
                "est jouée plusieurs fois : on obtient le temps pour débloquer chaque achat, l'argent gagné par minute et le temps " +
                "passé à chaque tâche.", MessageType.None);

            if (!parametres)
            {
                if (GUILayout.Button("Créer les paramètres du simulateur", GUILayout.Height(28)))
                {
                    parametres = CreateInstance<ParametresSimulateur>();
                    AssetDatabase.CreateAsset(parametres, CheminParametres);
                    AssetDatabase.SaveAssets();
                }
                return;
            }

            defilementReglages = EditorGUILayout.BeginScrollView(defilementReglages, GUILayout.MinHeight(220), GUILayout.MaxHeight(position.height * 0.55f));
            Editor.CreateCachedEditor(parametres, null, ref editeur);
            editeur.OnInspectorGUI();
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space();
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Lancer la simulation", GUILayout.Height(30))) Lancer();
                using (new EditorGUI.DisabledScope(dossier == null))
                    if (GUILayout.Button("Ouvrir les résultats", GUILayout.Height(30), GUILayout.Width(160))) EditorUtility.RevealInFinder(Path.Combine(dossier, "resume.md"));
            }

            if (manques.Count > 0)
                EditorGUILayout.HelpBox("Pas trouvé (valeurs du code à la place) :\n– " + string.Join("\n– ", manques), MessageType.Warning);
            if (resume == null) return;
            EditorGUILayout.LabelField(dossier, EditorStyles.miniLabel);
            defilementResume = EditorGUILayout.BeginScrollView(defilementResume);
            EditorGUILayout.TextArea(resume, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();
        }

        void Lancer()
        {
            manques.Clear();
            var valeurs = LectureValeurs.Lire(manques);
            var p = parametres.parametres;
            if (p.strategies.Count == 0)
            {
                EditorUtility.DisplayDialog("Simulateur", "Ajoute au moins une stratégie.", "OK");
                return;
            }
            try
            {
                var parties = RapportSimulation.JouerTout(valeurs, p,
                    progres => EditorUtility.DisplayProgressBar("Simulateur d'économie", $"Parties jouées : {progres:P0}", progres));
                string racine = Path.GetDirectoryName(Application.dataPath);
                dossier = Path.Combine(racine, "Simulations", DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
                resume = RapportSimulation.Ecrire(dossier, valeurs, p, parties);
                Debug.Log($"Ranch : simulation terminée ({parties.Count} parties) → {dossier}");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }
    }
}

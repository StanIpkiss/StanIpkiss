using System;
using System.IO;
using Ranch.Tests;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Lance les scénarios du banc d'essai (Scripts/Test, voir Docs/Tests.md) : menu « Ranch > Tests > Lancer les scénarios » (tous), ou en ligne de commande
    //   Unity.exe -batchmode -projectPath ... -executeMethod Ranch.Editeur.LanceurTests.Executer -scenarios Nom1,Nom2 -logFile ...
    // (sans -quit : le banc quitte lui-même, code 0 si tout est réussi, 1 sinon). Le rapport est dans Logs/Tests/derniere/.
    public static class LanceurTests
    {
        [OutilRanch("Ranch/Tests/Lancer les scénarios")]
        public static void LancerTous() => Lancer(new string[0]);

        [OutilRanch("Ranch/Tests/Ouvrir le dernier rapport")]
        public static void OuvrirRapport()
        {
            string rapport = Path.Combine(Banc.DossierRapport, "rapport.txt");
            if (File.Exists(rapport)) EditorUtility.RevealInFinder(rapport);
            else Debug.Log("Banc : pas encore de rapport.");
        }

        public static void Executer()
        {
            var args = Environment.GetCommandLineArgs();
            // -avant Type.Methode,... : des migrations jouées d'abord (dans le miroir : essayer une migration avant que Benjamin la lance chez lui).
            int a = Array.IndexOf(args, "-avant");
            if (a >= 0 && a + 1 < args.Length)
                foreach (var nom in args[a + 1].Split(','))
                {
                    int point = nom.LastIndexOf('.');
                    var type = Type.GetType(nom.Substring(0, point));
                    var methode = type?.GetMethod(nom.Substring(point + 1), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                    if (methode == null) Debug.LogError($"Banc : migration introuvable : {nom}");
                    else methode.Invoke(null, null);
                }
            int i = Array.IndexOf(args, "-scenarios");
            Lancer(i >= 0 && i + 1 < args.Length ? args[i + 1].Split(',') : new string[0]);
        }

        static void Lancer(string[] noms)
        {
            if (EditorApplication.isPlaying) return;
            // Le banc ouvre une scène vide à la place de la scène ouverte : ses changements pas enregistrés seraient jetés.
            // Hors batch, Unity propose de les enregistrer ; « Annuler » = pas de banc (2026-11-17).
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                Debug.Log("Banc : annulé (la scène ouverte a des changements que tu n'as pas voulu enregistrer ; rien n'est perdu).");
                return;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(Banc.FichierDemande));
            File.WriteAllText(Banc.FichierDemande, string.Join(",", noms.Length == 0 ? new[] { "*" } : noms));
            // Les modèles que l'éditeur met en place seul au chargement (migrations « si incomplet ») : en batch, avant le mode Jeu.
            AjoutModeleJoueur.PreparerSiBesoin();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);   // une scène vide, jamais enregistrée
            EditorApplication.EnterPlaymode();
        }
    }
}

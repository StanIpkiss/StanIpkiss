using System.IO;
using Ranch.Tests;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les essais du banc (voir Docs/Tests.md) joués DANS l'éditeur de Benjamin, là où il joue (sa scène ouverte, telle qu'elle est en
    // mémoire), et pas seulement dans le miroir. Demandé par Benjamin le 2026-10-26 : le miroir ne voyait pas un défaut que lui voyait.
    //  - Il coche « Ranch > Tests > Laisser Claude lancer les essais ici » (une fois, gardé par machine).
    //  - Claude écrit Logs/Tests/demande_editeur.txt (noms des scénarios) : Tools/Test/lancer-dans-editeur.ps1.
    //  - L'éditeur, hors du mode Play et hors compilation, lance le banc dans la scène ouverte (pas de nouvelle scène : rien n'est perdu) ;
    //    le banc quitte le mode Play à la fin ; le rapport est dans Logs/Tests/derniere/ ; l'avancement dans Logs/Tests/etat_editeur.txt.
    [InitializeOnLoad]
    public static class EssaisDansEditeur
    {
        const string Menu = "Ranch/Tests/Laisser Claude lancer les essais ici";
        const string Cle = "Ranch.EssaisDansEditeur";
        static double prochainCoup;
        static readonly System.Collections.Generic.List<string> erreurs = new System.Collections.Generic.List<string>();

        static string Dossier => Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "Tests");
        public static string FichierDemande => Path.Combine(Dossier, "demande_editeur.txt");
        public static string FichierEtat => Path.Combine(Dossier, "etat_editeur.txt");

        static bool Permis => EditorPrefs.GetBool(Cle, false);

        static EssaisDansEditeur()
        {
            if (Application.isBatchMode) return;
            EditorApplication.update += Surveiller;
            // Les erreurs de la dernière compilation (une compilation ratée ne recharge pas les scripts : ce code-ci les reçoit).
            UnityEditor.Compilation.CompilationPipeline.compilationStarted += _ => erreurs.Clear();
            UnityEditor.Compilation.CompilationPipeline.assemblyCompilationFinished += (_, messages) =>
            {
                foreach (var m in messages)
                    if (m.type == UnityEditor.Compilation.CompilerMessageType.Error) erreurs.Add(m.message);
            };
            EditorApplication.playModeStateChanged += etat =>
            {
                if (etat == PlayModeStateChange.EnteredEditMode && File.Exists(FichierEtat) && File.ReadAllText(FichierEtat).StartsWith("en cours"))
                    Ecrire("fini");
                if (etat == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(CleEssai, false))
                {
                    SessionState.SetBool(CleEssai, false);
                    Application.runInBackground = SessionState.GetBool(CleArrierePlan, false);
                }
            };
            EditorApplication.update += GarderEnMarche;
        }

        // Unity sans le focus ne fait presque plus avancer le jeu (Benjamin devait cliquer sur sa fenêtre, 2026-10-30 ; Windows refuse qu'un programme en
        // arrière-plan la mette devant) : pendant un essai lancé ici, le jeu tourne aussi en arrière-plan et chaque passage de l'éditeur fait avancer une image.
        // Remis comme avant à la fin de l'essai (le jeu de Benjamin n'est pas touché). Gardé dans SessionState (le Play rapide remet les static à zéro).
        const string CleEssai = "Ranch.EssaiEnCours", CleArrierePlan = "Ranch.ArrierePlanAvant";

        static void GarderEnMarche()
        {
            if (!EditorApplication.isPlaying || !SessionState.GetBool(CleEssai, false)) return;
            if (!Application.runInBackground) Application.runInBackground = true;
            EditorApplication.QueuePlayerLoopUpdate();
        }

        [MenuItem(Menu)]
        static void Basculer()
        {
            EditorPrefs.SetBool(Cle, !Permis);
            Debug.Log(Permis ? "Ranch : Claude peut lancer les essais du banc dans cet éditeur (seulement hors du mode Play)."
                             : "Ranch : Claude ne lance plus d'essais dans cet éditeur (il reste le miroir).");
        }

        [MenuItem(Menu, true)]
        static bool Coche()
        {
            UnityEditor.Menu.SetChecked(Menu, Permis);
            return true;
        }

        static void Surveiller()
        {
            if (EditorApplication.timeSinceStartup < prochainCoup) return;
            prochainCoup = EditorApplication.timeSinceStartup + 1.0;
            if (!File.Exists(FichierDemande)) return;
            if (!Permis)
            {
                File.Delete(FichierDemande);
                Ecrire("refusé : Benjamin n'a pas coché « " + Menu + " »");
                return;
            }
            // Jamais pendant qu'il joue ou que Unity compile : la demande attend.
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            // Les scripts modifiés par Claude sont compilés AVANT la partie (sinon la compilation tombe pendant l'essai et le coupe).
            AssetDatabase.Refresh();
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            // Les scripts ne compilent pas : l'éditeur garderait l'ANCIEN code et l'essai mentirait (deux fois le 2026-10-29). Refusé, avec les erreurs.
            if (EditorUtility.scriptCompilationFailed)
            {
                File.Delete(FichierDemande);
                Ecrire("refusé : les scripts ne compilent pas (l'essai jouerait l'ancien code) :\n" +
                       (erreurs.Count > 0 ? string.Join("\n", erreurs.GetRange(0, System.Math.Min(6, erreurs.Count))) : "voir la console"));
                return;
            }
            string noms = File.ReadAllText(FichierDemande).Trim();
            File.Delete(FichierDemande);
            Ecrire("en cours : " + noms);
            Debug.Log($"Ranch : Claude lance un essai dans cet éditeur ({noms}) : le mode Play démarre, il s'arrête tout seul à la fin.");
            Lancer(noms);
        }

        // Joue ces scénarios dans la scène ouverte (aussi pour les boutons de l'éditeur, comme l'atelier de prise en main).
        public static void Lancer(string noms)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            // Les défauts de liens et de prefabs d'abord : un essai qui rate pour un lien cassé ne dit rien du comportement.
            VerificateurProjet.VerifierSceneOuverte();
            Directory.CreateDirectory(Path.GetDirectoryName(Banc.FichierDemande));
            File.WriteAllText(Banc.FichierDemande, string.IsNullOrEmpty(noms) ? "*" : noms);
            AjoutModeleJoueur.PreparerSiBesoin();
            SessionState.SetBool(CleArrierePlan, Application.runInBackground);
            SessionState.SetBool(CleEssai, true);
            EditorApplication.EnterPlaymode();
        }

        static void Ecrire(string texte)
        {
            Directory.CreateDirectory(Dossier);
            File.WriteAllText(FichierEtat, texte + "\n" + System.DateTime.Now.ToString("HH:mm:ss"));
        }
    }
}

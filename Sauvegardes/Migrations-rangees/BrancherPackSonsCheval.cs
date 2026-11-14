using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (relançable) : branche le pack de sons « All In One Horse » (Assets/Market/All_In_One_Horse_v1, acheté par Benjamin le 2026-11-02) :
    //  - les SABOTS (Sons/Cheval/SonsSabots.asset) : une ligne par sol, pas et trot = les pas du sol, galop = sa version « course » (_Run) s'il y en a une,
    //    impacts = les pas. Ses fichiers sont des appuis d'UN sabot avec une longue traîne (0,3 à 1,2 s, mesuré) : `dureeMaxCoup` passe à 1,5 s pour qu'ils
    //    soient joués comme des coups (un par sabot posé), pas comme des foulées entières. L'ancien réglage est d'abord copié dans
    //    `SonsSabots_avant_pack.asset` (une seule fois) : pour revenir en arrière, recopier ses listes.
    //  - les ÉBROUEMENTS au galop (SouffleCheval, posé sur le prefab Cheval s'il n'y est pas ; de temps en temps, pas à chaque foulée) : les 11
    //    ébrouements (Voices/Horse_snortgrunt_*).
    //  - la CHUTE (ChuteCheval, posé sur le prefab s'il n'y est pas) : les 8 chutes au sol (Body_Falls/Horse_Body_Fall_Ground_*).
    //  - le CUIR de la selle (SelleSonore, posé sur le prefab s'il n'y est pas) : les 15 « Riding_Human » (cuir, d'après Benjamin qui les a écoutés).
    //  - (plus de traitement général du « poids » : seule l'herbe a des sons égalisés, Sabots/Herbe_Grave, sur sa ligne en « sons bruts ».)
    // Les listes de sons sont remplacées à chaque lancement (le pack est la source) ; les volumes et autres réglages ne sont pas touchés.
    public static class BrancherPackSonsCheval
    {
        const string Pack = "Assets/Market/All_In_One_Horse_v1";
        const string CheminSons = "Assets/Ranch/Sons/Cheval/SonsSabots.asset";
        const string CheminSauvegarde = "Assets/Ranch/Sons/Cheval/SonsSabots_avant_pack.asset";
        const string CheminPrefab = "Assets/Ranch/Prefabs/Chevaux/Cheval.prefab";

        // Sol du jeu -> dossier des pas (pas, trot, impacts), dossier du galop.
        static readonly Dictionary<TypeSol, (string pas, string galop)> Dossiers = new Dictionary<TypeSol, (string, string)>
        {
            { TypeSol.Terre, ("Soil", "Soil") },
            // Herbe : les « Grass » du pack (Benjamin, 2026-11-02 : « mets les sons du pack que j'ai mis » ; un essai avec les « Soil » a été refusé).
            { TypeSol.Herbe, ("Grass", "Grass") },
            { TypeSol.Sable, ("Sand", "Sand_Run") },
            { TypeSol.Cailloux, ("Gravel", "Gravel_Run") },
            { TypeSol.Bois, ("Wood", "Wood_Run") },
            { TypeSol.Beton, ("Stone", "Rock_Run") },
            { TypeSol.Boue, ("MuddyWater", "MuddyWater") },
            { TypeSol.Eau, ("Water", "Water_Run") },
            { TypeSol.Neige, ("Snow", "Snow_Run") },
        };

        [MenuItem("Ranch/Migrations/Cheval : brancher le pack de sons (All In One Horse)")]
        public static void Lancer()
        {
            if (!AssetDatabase.IsValidFolder(Pack))
            {
                Debug.LogError($"Cheval : le pack de sons n'est pas dans {Pack}.");
                return;
            }
            var bilan = new List<string>();
            BrancherSabots(bilan);
            BrancherPrefab(bilan);
            AssetDatabase.SaveAssets();
            Debug.Log("Cheval : pack de sons branché.\n" + string.Join("\n", bilan));
        }

        static AudioClip[] Sons(string dossier, string debutNom = null) =>
            AssetDatabase.FindAssets("t:AudioClip", new[] { dossier }).Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => debutNom == null || Path.GetFileName(p).StartsWith(debutNom))
                .OrderBy(p => p).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Where(c => c).ToArray();

        static void BrancherSabots(List<string> bilan)
        {
            var sons = AssetDatabase.LoadAssetAtPath<SonsSabots>(CheminSons);
            if (!sons)
            {
                bilan.Add($"pas de {CheminSons} : lance d'abord « Cheval : bruit des sabots (sons par sol) »");
                return;
            }
            if (!AssetDatabase.LoadAssetAtPath<SonsSabots>(CheminSauvegarde))
            {
                AssetDatabase.CopyAsset(CheminSons, CheminSauvegarde);
                bilan.Add($"ancien réglage des sabots copié dans {CheminSauvegarde}");
            }
            var so = new SerializedObject(sons);
            so.FindProperty("dureeMaxCoup").floatValue = 1.5f;
            // (Retiré le 2026-11-02 : la couche de poids — des coups enregistrés sur l'herbe, entendus sur tous les sols —, la coupure des aigus à 3 kHz,
            // la hauteur 0,92 et les variantes 15 % / 4 % rendaient tous les sols pareils ; Benjamin : « les effets de l'herbe restent pour l'herbe, le
            // reste normalement ».)
            var sols = so.FindProperty("sols");
            for (int i = 0; i < sols.arraySize; i++)
            {
                var ligne = sols.GetArrayElementAtIndex(i);
                var sol = (TypeSol)ligne.FindPropertyRelative("sol").enumValueIndex;
                if (!Dossiers.TryGetValue(sol, out var d)) continue;
                // Un sol « sons bruts » garde ses sons (2026-11-02 : l'herbe revenue aux sons de Benjamin d'avant le pack, « rien ne va » avec le pack).
                if (ligne.FindPropertyRelative("sonsBruts").boolValue)
                {
                    bilan.Add($"{sol} : sons bruts, gardé tel quel");
                    continue;
                }
                var pas = Sons($"{Pack}/Footsteps/{d.pas}/Audio");
                var galop = Sons($"{Pack}/Footsteps/{d.galop}/Audio");
                Remplir(ligne.FindPropertyRelative("pas"), pas);
                Remplir(ligne.FindPropertyRelative("trot"), pas);
                Remplir(ligne.FindPropertyRelative("galop"), galop);
                Remplir(ligne.FindPropertyRelative("impacts"), pas);
                // L'herbe étouffe : un peu moins fort que la terre (seulement si le volume n'a pas été réglé à la main).
                var volume = ligne.FindPropertyRelative("volume");
                if (sol == TypeSol.Herbe && Mathf.Approximately(volume.floatValue, 1f)) volume.floatValue = 0.8f;
                bilan.Add($"{sol} : {pas.Length} pas ({d.pas}), {galop.Length} au galop ({d.galop}), volume {volume.floatValue:0.##}");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(sons);
        }

        static void Remplir(SerializedProperty liste, AudioClip[] clips)
        {
            liste.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) liste.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }

        static void BrancherPrefab(List<string> bilan)
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab))
            {
                bilan.Add($"pas de {CheminPrefab}");
                return;
            }
            var souffles = Sons($"{Pack}/Voices/Audio", "Horse_snortgrunt");
            var chutes = Sons($"{Pack}/Body_Falls/Audio", "Horse_Body_Fall_Ground");
            var racine = PrefabUtility.LoadPrefabContents(CheminPrefab);
            try
            {
                var souffle = racine.GetComponent<SouffleCheval>();
                if (!souffle) souffle = racine.AddComponent<SouffleCheval>();
                var so = new SerializedObject(souffle);
                Remplir(so.FindProperty("souffles"), souffles);
                so.ApplyModifiedPropertiesWithoutUndo();

                // Le cuir de la selle : les « Riding_Human » du pack (Benjamin, 2026-11-02 : « les sons de cuir se trouvent dans Riding Human »).
                var cuir = Sons($"{Pack}/Riding_Human/Audio", "Horse_Riding");
                var selle = racine.GetComponent<SelleSonore>();
                if (!selle) selle = racine.AddComponent<SelleSonore>();
                so = new SerializedObject(selle);
                Remplir(so.FindProperty("grincements"), cuir);
                so.ApplyModifiedPropertiesWithoutUndo();
                bilan.Add($"prefab Cheval : {cuir.Length} sons de cuir (SelleSonore)");

                var chute = racine.GetComponent<ChuteCheval>();
                if (!chute) chute = racine.AddComponent<ChuteCheval>();
                so = new SerializedObject(chute);
                Remplir(so.FindProperty("sonsChute"), chutes);
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
                bilan.Add($"prefab Cheval : {souffles.Length} souffles (SouffleCheval), {chutes.Length} chutes (ChuteCheval)");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(racine);
            }
        }
    }
}

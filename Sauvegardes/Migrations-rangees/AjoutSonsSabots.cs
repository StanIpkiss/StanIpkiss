using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (relançable) : le bruit des sabots du cheval. Voir Docs/Chevaux.md « Bruit des sabots ».
    //  - Assets/Ranch/Sons/Cheval/SonsSabots.asset : une ligne par sol (Terre, Herbe, Sable…), où Benjamin glisse ses sons (jamais recréé) ;
    //  - Assets/Ranch/Sons/Cheval/Sabots/<Sol>/ : un dossier par sol pour ranger ses fichiers (rien n'y est lu directement) ;
    //  - SabotsCheval sur la racine du prefab Chevaux/Cheval, relié au fichier des sons, et une Audio Source sous l'os de chaque sabot.
    // Les changements de réglages qui ont suivi sont des ÉTAPES numérotées, jouées chacune UNE fois par machine (le numéro de la dernière jouée est
    // gardé dans EditorPrefs) et seulement sur une valeur encore égale à celle d'avant : une valeur choisie ensuite par Benjamin, même égale à une
    // ancienne valeur par défaut, n'est plus jamais touchée (avant, chaque nouvelle version rejouait toutes les étapes).
    //   2 : seuil de levée 0,09 -> 0,12 m (il sonnait deux fois au trot).          3 : distance de plein volume du fichier 3 -> 1 m.
    //   4 : les Audio Source dans le prefab (Benjamin : les voir et les régler).     5 : fusionCoups 0,04 -> 0,075 s, intervalleMin 0,12 -> 0,2 s.
    //   6 : fusionCoups 0,075 -> 0,11 s.                                             7 : variations artificielles retirées (hauteurs 1, ±2 %, 5 %).
    //   8 : variationVolume 0,2 -> 0,05.                                             9 : volumes du pas 0,45 -> 0,8 et du trot 0,7 -> 0,9, distances
    //                                                                                    minimales 1 -> 2 m (« je n'arrive pas à entendre le son »).
    //  10 : les deux « Son foulée » retirés du prefab (les foulées jouent maintenant depuis les sabots ; « Son foulée 2 » portait à 1,5 m et la
    //       première foulée de chaque galop était muette).
    // Lancée seule (accord de Benjamin, 2026-10-26), et depuis le menu.
    public static partial class ConstructeurScene
    {
        const string DossierSonsCheval = "Assets/Ranch/Sons/Cheval";
        const string CheminSonsSabots = DossierSonsCheval + "/SonsSabots.asset";
        const int VersionSonsSabots = 10;
        static string CleVersionSabots => "Ranch.SonsSabotsVersion." + Application.dataPath.GetHashCode();

        // La dernière étape jouée sur cette machine (les clés d'avant, une par version, comptent).
        static int VersionSabotsFaite()
        {
            int v = EditorPrefs.GetInt(CleVersionSabots, 0);
            for (int k = 9; k >= 2 && v == 0; k--)
                if (EditorPrefs.GetBool($"Ranch.SonsSabots{k}." + Application.dataPath.GetHashCode(), false)) v = k;
            if (v == 0 && EditorPrefs.GetBool("Ranch.SonsSabots1." + Application.dataPath.GetHashCode(), false)) v = 1;
            return v;
        }

        static readonly (string os, string nom)[] SabotsDuCheval =
        {
            ("f_leg_5_L", "Son sabot avant gauche"), ("f_leg_5_R", "Son sabot avant droit"),
            ("b_leg_5_L", "Son sabot arrière gauche"), ("b_leg_5_R", "Son sabot arrière droit"),
        };

        // Les sources des sabots dans le prefab, reliées à SabotsCheval (seulement celles qui manquent). Rend ce qui a été posé.
        static string PoserSourcesSabots(GameObject contenu, SabotsCheval sabots)
        {
            var reglages = new SerializedObject(sabots);
            var liste = reglages.FindProperty("sourcesSabots");
            liste.arraySize = 4;
            var os = contenu.GetComponentsInChildren<Transform>(true);
            var poses = new System.Collections.Generic.List<string>();
            for (int i = 0; i < 4; i++)
            {
                if (liste.GetArrayElementAtIndex(i).objectReferenceValue) continue;
                var parent = Array.Find(os, t => t.name == SabotsDuCheval[i].os);
                if (!parent) { poses.Add($"os {SabotsDuCheval[i].os} introuvable"); continue; }
                liste.GetArrayElementAtIndex(i).objectReferenceValue = NouvelleSource(SabotsDuCheval[i].nom, parent);
                poses.Add(SabotsDuCheval[i].nom);
            }
            reglages.ApplyModifiedPropertiesWithoutUndo();
            return poses.Count == 0 ? "" : "sources posées : " + string.Join(", ", poses);
        }

        // Les mêmes réglages que les sources créées en jeu : 3D, sans Doppler, plein volume jusqu'à 2 m, muette à 40 m (SabotsCheval refait la courbe).
        static AudioSource NouvelleSource(string nom, Transform parent)
        {
            var objet = new GameObject(nom);
            objet.transform.SetParent(parent, false);
            var source = objet.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            source.minDistance = 2f;
            source.maxDistance = 40f;
            return source;
        }

        [InitializeOnLoadMethod]
        static void SonsSabotsSiPret()
        {
            EditorApplication.delayCall += SonsSabotsQuandPret;
        }

        static void SonsSabotsQuandPret()
        {
            if (Application.isBatchMode || VersionSabotsFaite() >= VersionSonsSabots) return;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += SonsSabotsQuandPret;
                return;
            }
            if (!TrouverPrefab("Cheval")) return;
            AjouterSonsSabots();
        }

        // Une étape de réglage : la valeur n'est changée que si elle vaut encore `avant`.
        static bool Etape(SerializedObject reglages, string champ, float avant, float apres, ref string bilan)
        {
            var p = reglages.FindProperty(champ);
            if (p == null || !Mathf.Approximately(p.floatValue, avant)) return false;
            p.floatValue = apres;
            bilan += $" ; {champ} {avant:0.###} -> {apres:0.###}";
            return true;
        }

        [MenuItem("Ranch/Migrations/Cheval : bruit des sabots (sons par sol)")]
        public static void AjouterSonsSabots()
        {
            int faite = VersionSabotsFaite();

            // 1. Les dossiers et le fichier des sons.
            CreerDossiers(DossierSonsCheval + "/Sabots");
            foreach (var sol in (TypeSol[])Enum.GetValues(typeof(TypeSol))) CreerDossiers($"{DossierSonsCheval}/Sabots/{sol}");
            var sons = AssetDatabase.LoadAssetAtPath<SonsSabots>(CheminSonsSabots);
            string fichier = "déjà là, gardé";
            if (sons)
            {
                var reglages = new SerializedObject(sons);
                if (faite < 3) Etape(reglages, "distanceMin", 3f, 1f, ref fichier);
                if (faite < 7)
                    foreach (var (champ, avant, apres) in new[] { ("hauteurAnterieurs", 1.04f, 1f), ("volumeAnterieurs", 0.85f, 1f),
                                                                  ("hauteurPosterieurs", 0.94f, 1f), ("variationHauteurImpacts", 0.06f, 0.02f),
                                                                  ("variationVolume", 0.15f, 0.05f) })
                        Etape(reglages, champ, avant, apres, ref fichier);
                if (faite < 8) Etape(reglages, "variationVolume", 0.2f, 0.05f, ref fichier);
                if (faite < 9)
                {
                    Etape(reglages, "volumePas", 0.45f, 0.8f, ref fichier);
                    Etape(reglages, "volumeTrot", 0.7f, 0.9f, ref fichier);
                    Etape(reglages, "distanceMin", 1f, 2f, ref fichier);
                }
                reglages.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(sons);
            }
            else
            {
                sons = ScriptableObject.CreateInstance<SonsSabots>();
                AssetDatabase.CreateAsset(sons, CheminSonsSabots);   // OnValidate crée une ligne par sol
                EditorUtility.SetDirty(sons);
                fichier = "créé";
            }

            // 2. Le composant et les sources sur le cheval.
            var prefab = TrouverPrefab("Cheval");
            string resultat = "prefab Cheval introuvable";
            if (prefab)
            {
                resultat = "SabotsCheval déjà sur le prefab, gardé";
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    var sabots = contenu.GetComponent<SabotsCheval>();
                    bool change = false;
                    if (sabots)
                    {
                        var reglages = new SerializedObject(sabots);
                        if (faite < 2) change |= Etape(reglages, "seuilLeve", 0.09f, 0.12f, ref resultat);
                        if (faite < 5) change |= Etape(reglages, "intervalleMin", 0.12f, 0.2f, ref resultat);
                        if (faite < 6)
                        {
                            change |= Etape(reglages, "fusionCoups", 0.04f, 0.11f, ref resultat);
                            change |= Etape(reglages, "fusionCoups", 0.075f, 0.11f, ref resultat);
                        }
                        reglages.ApplyModifiedPropertiesWithoutUndo();
                    }
                    else
                    {
                        if (!contenu.GetComponent<Cheval>()) return false;
                        sabots = contenu.AddComponent<SabotsCheval>();
                        Lier(sabots, "sons", sons);
                        resultat = "SabotsCheval ajouté au prefab Cheval";
                        change = true;
                    }
                    foreach (var source in contenu.GetComponentsInChildren<AudioSource>(true))
                    {
                        if (faite < 9 && source.name.StartsWith("Son sabot") && Mathf.Approximately(source.minDistance, 1f))
                        {
                            source.minDistance = 2f;
                            resultat += $" ; {source.name} : Min Distance 1 -> 2 m";
                            change = true;
                        }
                        // 10 : les « Son foulée » (posés par l'étape 4) ne servent plus.
                        if (faite < 10 && source.name.StartsWith("Son foulée") && source.transform.parent == contenu.transform)
                        {
                            resultat += $" ; {source.name} retiré";
                            UnityEngine.Object.DestroyImmediate(source.gameObject);
                            change = true;
                        }
                    }
                    string poses = PoserSourcesSabots(contenu, sabots);
                    if (poses != "") { resultat += " ; " + poses; change = true; }
                    return change;
                });
            }
            AssetDatabase.SaveAssets();
            EditorPrefs.SetInt(CleVersionSabots, VersionSonsSabots);
            Debug.Log($"Ranch : bruit des sabots : {CheminSonsSabots} {fichier} ; {resultat}.");
        }

        static void CreerDossiers(string chemin)
        {
            if (AssetDatabase.IsValidFolder(chemin)) return;
            string parent = Path.GetDirectoryName(chemin).Replace('\\', '/');
            CreerDossiers(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(chemin));
        }
    }
}

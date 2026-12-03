using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LES TENUES DES CLANS (2026-12-03, Benjamin : « je t'ai exporté toutes les tenues des clans pour qu'on fasse la différence ; branche-les
    // et fais en sorte que chaque clan ait les tenues qu'il faut ») : Modeles/Clans/Clans.fbx contient 12 personnages complets (tête aux
    // pieds) : SM_Clans_<Hill|Fox|Reed>_01…04, chacun sur son squelette RIG_Clans_… (mêmes os que les PNJ).
    // « Ranch > PNJ > Habiller les clans (tenues de Clans.fbx) » :
    //  1. un prefab par tenue, Prefabs/NPC/TenuesClans/TenueClan_<clan>_0N (son squelette et son maillage ; créé une fois, jamais écrasé) ;
    //  2. chaque fiche de personnage (CreatorPersonnages) d'un clan reçoit une tenue de son clan (« Tenue de clan », ProfilPnj.tenueDeClan),
    //     les 4 tenues réparties dans l'ordre des noms ; une fiche qui a déjà sa tenue n'est JAMAIS changée. Le clan d'une fiche : son champ
    //     « Clan », sinon son nom (… Hill, … Reed, … Fox) ou un homme de main connu des Hill (Carl Vance, Wes Turner, Roy Mercer) : alors son
    //     champ « Clan » est rempli aussi. À changer à la main : la fiche (créateur de personnages), « Tenue de clan ».
    // Le personnage porte alors la tenue complète, telle qu'elle est (ApparencePnj : ses matériaux, ses tatouages, rien de recolorié).
    public static partial class ConstructeurScene
    {
        const string CheminFbxClans = "Assets/Ranch/Modeles/Clans/Clans.fbx";
        const string DossierTenuesClans = "Assets/Ranch/Prefabs/NPC/TenuesClans";
        static readonly Clan[] ClansHabilles = { Clan.Hill, Clan.Fox, Clan.Reed };
        static readonly string[] HommesDeMainHill = { "Carl Vance", "Wes Turner", "Roy Mercer" };

        // (2026-12-03, Benjamin : « pourquoi les Hill ne sont pas habillés comme je t'ai dit ? » : l'outil n'avait jamais été lancé) : TOUT
        // SEUL à la compilation, dès qu'un personnage d'un clan n'a pas de tenue (ou que les prefabs des tenues manquent). Comme l'outil :
        // une tenue déjà choisie n'est jamais changée.
        [InitializeOnLoadMethod]
        static void HabillerLesClansSiBesoin() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !AssetDatabase.LoadAssetAtPath<GameObject>(CheminFbxClans)) return;
            bool besoin = !AssetDatabase.IsValidFolder(DossierTenuesClans);
            if (!besoin)
                foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj", new[] { ProfilPnj.Dossier }))
                {
                    var fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid));
                    if (fiche && !fiche.tenueDeClan && ClanDeLaFiche(fiche) != Clan.Aucun) { besoin = true; break; }
                }
            if (besoin) HabillerLesClans();
        };

        [OutilRanch("Ranch/PNJ/Habiller les clans (tenues de Clans.fbx)")]
        static void HabillerLesClans()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Tenues des clans : sortir du mode Play d'abord."); return; }
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CheminFbxClans);
            if (!fbx) { Debug.LogError($"Tenues des clans : {CheminFbxClans} introuvable."); return; }

            // 1. les prefabs des tenues
            var tenues = new Dictionary<Clan, List<GameObject>>();
            int crees = 0;
            foreach (var clan in ClansHabilles)
            {
                tenues[clan] = new List<GameObject>();
                for (int i = 1; i <= 4; i++)
                {
                    var prefab = PrefabTenue(fbx, clan, i, ref crees);
                    if (prefab) tenues[clan].Add(prefab);
                }
            }

            // 2. les fiches des clans
            var parClan = new Dictionary<Clan, List<ProfilPnj>>();
            foreach (var clan in ClansHabilles) parClan[clan] = new List<ProfilPnj>();
            foreach (var guid in AssetDatabase.FindAssets("t:ProfilPnj", new[] { ProfilPnj.Dossier }))
            {
                var fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>(AssetDatabase.GUIDToAssetPath(guid));
                if (!fiche) continue;
                var clan = ClanDeLaFiche(fiche);
                if (clan == Clan.Aucun) continue;
                parClan[clan].Add(fiche);
            }
            var rapport = new List<string>();
            int habilles = 0, gardes = 0;
            foreach (var clan in ClansHabilles)
            {
                var liste = parClan[clan];
                liste.Sort((a, b) => string.CompareOrdinal(a.nom, b.nom));
                var dispo = tenues[clan];
                for (int i = 0; i < liste.Count; i++)
                {
                    var fiche = liste[i];
                    bool clanRempli = fiche.clan == Clan.Aucun;
                    if (fiche.tenueDeClan) { gardes++; rapport.Add($"{clan} · {fiche.nom} : garde {fiche.tenueDeClan.name}"); if (!clanRempli) continue; }
                    Undo.RecordObject(fiche, "Habiller les clans");
                    if (clanRempli) fiche.clan = clan;
                    if (!fiche.tenueDeClan && dispo.Count > 0)
                    {
                        fiche.tenueDeClan = dispo[i % dispo.Count];
                        habilles++;
                        rapport.Add($"{clan} · {fiche.nom} : {fiche.tenueDeClan.name}{(clanRempli ? " (clan rempli d'après son nom)" : "")}");
                    }
                    fiche.Toucher();
                    EditorUtility.SetDirty(fiche);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Tenues des clans : {crees} prefab(s) de tenue créé(s) dans {DossierTenuesClans} ; {habilles} personnage(s) habillé(s), {gardes} gardé(s) " +
                      $"(Hill {parClan[Clan.Hill].Count}, Fox {parClan[Clan.Fox].Count}, Reed {parClan[Clan.Reed].Count}).\n" + string.Join("\n", rapport));
        }

        static Clan ClanDeLaFiche(ProfilPnj fiche)
        {
            if (fiche.clan != Clan.Aucun) return fiche.clan;
            string nom = " " + (fiche.nom ?? "") + " ";
            if (nom.Contains(" Hill ")) return Clan.Hill;
            if (nom.Contains(" Reed ")) return Clan.Reed;
            if (nom.Contains(" Fox ")) return Clan.Fox;
            foreach (var n in HommesDeMainHill) if (fiche.nom == n) return Clan.Hill;
            return Clan.Aucun;
        }

        // La tenue n° i du clan : son squelette (RIG_Clans_<clan>_0i) et son maillage (SM_Clans_<clan>_0i), seuls, dans un prefab.
        static GameObject PrefabTenue(GameObject fbx, Clan clan, int i, ref int crees)
        {
            string nom = $"TenueClan_{clan}_{i:00}";
            string chemin = $"{DossierTenuesClans}/{nom}.prefab";
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(chemin);
            if (deja) return deja;
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Transform rig = null, maillage = null;
            foreach (var t in instance.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == $"RIG_Clans_{clan}_{i:00}") rig = t;
                if (t.name == $"SM_Clans_{clan}_{i:00}") maillage = t;
            }
            if (!rig || !maillage || !maillage.GetComponent<SkinnedMeshRenderer>())
            {
                Debug.LogError($"Tenues des clans : RIG_Clans_{clan}_{i:00} ou SM_Clans_{clan}_{i:00} (avec son SkinnedMeshRenderer) introuvable dans Clans.fbx.");
                Object.DestroyImmediate(instance);
                return null;
            }
            var racine = new GameObject(nom).transform;
            racine.SetPositionAndRotation(instance.transform.position, instance.transform.rotation);
            rig.SetParent(racine, true);
            if (!maillage.IsChildOf(racine)) maillage.SetParent(racine, true);
            // (2026-12-03) dans le FBX, les 12 personnages sont en file (décalés sur le côté) : le squelette est ramené au centre
            rig.localPosition = new Vector3(0f, rig.localPosition.y, 0f);
            Object.DestroyImmediate(instance);
            System.IO.Directory.CreateDirectory(DossierTenuesClans);
            var prefab = PrefabUtility.SaveAsPrefabAsset(racine.gameObject, chemin);
            Object.DestroyImmediate(racine.gameObject);
            crees++;
            return prefab;
        }
    }
}

using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ranch.Editeur
{
    // Migration (relançable) : niveaux de détail du modèle animé du cheval, maintenant qu'il porte le pelage non brossé (mèches low poly
    // `Pelage` et `Pelage_LOD1` du FBX, voir Docs/Chevaux.md « Modèle animé du cheval »). Pose un LODGroup sur la racine du prefab
    // `ChevalModele` (le prefab `Cheval` le contient : il en hérite) :
    //  - LOD0, de près : corps, crins, yeux + pelage complet ;
    //  - LOD1, à mi-distance : les mêmes + pelage allégé (moitié des mèches) ;
    //  - LOD2, de loin : sans pelage.
    // Les deux pelages ont des boîtes englobantes élargies comme le corps (cabrage, saut) et ne projettent pas d'ombre.
    // Pose aussi `PelageModele` (l'état de `Pelage` donné au shader : nuances non brossées du corps, mèches qui disparaissent au brossage).
    // Un LODGroup déjà posé reçoit les bons rendus ; s'il a des seuils réglés autrement, on demande (en batch : ils sont gardés).
    // Copie du prefab avant (Sauvegardes/Avant-lod-pelage-cheval_<date>/) ; rien d'autre du prefab n'est touché.
    public static class LodPelageCheval
    {
        const string CheminPrefab = "Assets/Ranch/Prefabs/Chevaux/ChevalModele.prefab";

        // Part de l'écran occupée par le cheval sous laquelle on passe au niveau suivant.
        const float SeuilLod1 = 0.35f, SeuilLod2 = 0.15f, SeuilDisparu = 0.01f;
        static readonly string[] Base = { "Corps", "Criniere", "Queue", "Oeil_G", "Oeil_D" };

        [OutilRanch("Ranch/Migrations/Cheval : pelage non brossé (rendu et LOD)")]
        public static void Lancer()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(CheminPrefab) == null)
            {
                Debug.LogError($"Cheval : {CheminPrefab} introuvable (lance d'abord « Cheval : importer le modèle animé »).");
                return;
            }
            // copie datée du prefab avant de le réenregistrer (2026-11-17)
            string copie = SauvegardeAvant.Faire("lod-pelage-cheval", CheminPrefab);
            if (copie == null)
            {
                Debug.LogError($"Cheval : copie de sécurité de {CheminPrefab} impossible : rien n'est touché.");
                return;
            }
            var racine = PrefabUtility.LoadPrefabContents(CheminPrefab);
            try
            {
                var rendus = racine.GetComponentsInChildren<SkinnedMeshRenderer>(true).ToDictionary(r => r.name, r => (Renderer)r);
                if (!rendus.ContainsKey("Pelage") || !rendus.ContainsKey("Pelage_LOD1"))
                {
                    Debug.LogError("Cheval : le FBX n'a pas encore le pelage (Pelage, Pelage_LOD1) : réexporter depuis Blender (Horses/Scripts/export_unity.py).");
                    return;
                }
                var manquants = Base.Where(n => !rendus.ContainsKey(n)).ToList();
                if (manquants.Count > 0)
                {
                    Debug.LogError($"Cheval : rendus introuvables dans le modèle : {string.Join(", ", manquants)}.");
                    return;
                }
                foreach (var nom in new[] { "Pelage", "Pelage_LOD1" })
                {
                    var peau = (SkinnedMeshRenderer)rendus[nom];
                    peau.shadowCastingMode = ShadowCastingMode.Off;
                    var corps = (SkinnedMeshRenderer)rendus["Corps"];
                    peau.localBounds = corps.localBounds;   // déjà élargie de 45 cm à la création du prefab
                }
                Renderer[] Avec(params string[] noms) => Base.Concat(noms).Select(n => rendus[n]).ToArray();
                // Pas de « ?? » : un composant Unity absent n'est pas un vrai null (la migration plantait ici, rien n'était enregistré).
                var groupe = racine.GetComponent<LODGroup>();
                // Des seuils déjà réglés (autres que ceux de la migration) ne sont plus écrasés d'office (2026-11-17) :
                // hors batch, Benjamin choisit ; en batch, ses seuils sont gardés.
                float s1 = SeuilLod1, s2 = SeuilLod2, s3 = SeuilDisparu;
                bool toucherLods = true;
                string seuilsGardes = "";
                if (groupe)
                {
                    var anciens = groupe.GetLODs();
                    bool memes = anciens.Length == 3 && Mathf.Approximately(anciens[0].screenRelativeTransitionHeight, SeuilLod1)
                                 && Mathf.Approximately(anciens[1].screenRelativeTransitionHeight, SeuilLod2)
                                 && Mathf.Approximately(anciens[2].screenRelativeTransitionHeight, SeuilDisparu);
                    if (!memes && anciens.Length > 0)
                    {
                        string actuels = string.Join(" / ", anciens.Select(l => l.screenRelativeTransitionHeight.ToString("P0")));
                        bool garder = Application.isBatchMode || EditorUtility.DisplayDialog("LOD du cheval",
                            $"Le LODGroup de ChevalModele a déjà des seuils réglés ({actuels}), différents de ceux de la migration " +
                            $"({SeuilLod1:P0} / {SeuilLod2:P0} / {SeuilDisparu:P0}).", "Garder mes seuils", "Remettre ceux de la migration");
                        if (garder)
                        {
                            // 3 niveaux : ses seuils, avec les bons rendus ; autre forme : le LODGroup n'est pas touché du tout
                            if (anciens.Length == 3)
                            {
                                s1 = anciens[0].screenRelativeTransitionHeight;
                                s2 = anciens[1].screenRelativeTransitionHeight;
                                s3 = anciens[2].screenRelativeTransitionHeight;
                            }
                            else toucherLods = false;
                            seuilsGardes = $" Tes seuils sont gardés ({actuels}).";
                        }
                    }
                }
                else groupe = racine.AddComponent<LODGroup>();
                if (toucherLods)
                {
                    groupe.SetLODs(new[]
                    {
                        new LOD(s1, Avec("Pelage")),
                        new LOD(s2, Avec("Pelage_LOD1")),
                        new LOD(s3, Avec()),
                    });
                    groupe.RecalculateBounds();
                }
                if (racine.GetComponent<PelageModele>() == null) racine.AddComponent<PelageModele>();   // l'état de Pelage -> le shader
                PrefabUtility.SaveAsPrefabAsset(racine, CheminPrefab);
                Debug.Log($"Cheval : LOD du pelage en place sur {CheminPrefab} (pelage complet au-dessus de {s1:P0} de l'écran, allégé jusqu'à {s2:P0}, puis sans pelage)." +
                          seuilsGardes + $" Copie d'avant : {copie}.");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(racine);
            }
        }
    }
}

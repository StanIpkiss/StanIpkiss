using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LES HILL À PIED EN VILLE (2026-12-03, Benjamin : « des gens du clan qui marchent dans la ville ») : quatre hommes des Hill de plus,
    // de vrais personnages (fiche au hasard, corps, dialogue de base), Prefabs/NPC/PnjEssai_<Cody|Wyatt|Travis|Clay|Jed|Luke|Boone|Colt>Hill ; leur clan est
    // « Hill » et, si les tenues de clan existent (« Habiller les clans »), chacun porte une tenue des Hill. Créés SEULEMENT s'ils manquent
    // (à la compilation), jamais retouchés ensuite. Puis ReglagesRanch.hommesAPied les reçoit (s'il est vide).
    public static partial class ConstructeurScene
    {
        static readonly (string cle, string nom)[] HillAPied =
        {
            ("CodyHill", "Cody Hill"), ("WyattHill", "Wyatt Hill"), ("TravisHill", "Travis Hill"), ("ClayHill", "Clay Hill"),
            // (même jour : 4 groupes de 2)
            ("JedHill", "Jed Hill"), ("LukeHill", "Luke Hill"), ("BooneHill", "Boone Hill"), ("ColtHill", "Colt Hill"),
            // (même jour : les gardes des livraisons)
            ("HoytHill", "Hoyt Hill"), ("LyleHill", "Lyle Hill"), ("RhettHill", "Rhett Hill"), ("ZekeHill", "Zeke Hill"), ("BurlHill", "Burl Hill"), ("CashHill", "Cash Hill"),
            // (même jour : 6 groupes de 3)
            ("AmosHill", "Amos Hill"), ("EliHill", "Eli Hill"), ("SilasHill", "Silas Hill"), ("OtisHill", "Otis Hill"), ("VirgilHill", "Virgil Hill"), ("FloydHill", "Floyd Hill"), ("RoscoeHill", "Roscoe Hill"), ("AbelHill", "Abel Hill"), ("JasperHill", "Jasper Hill"), ("EmmettHill", "Emmett Hill"),
        };

        [InitializeOnLoadMethod]
        static void HillAPiedSiAbsents() => EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool manque = false;
            foreach (var (cle, _) in HillAPied)
                if (!AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/NPC/PnjEssai_{cle}.prefab")) manque = true;
            if (!manque) return;
            CreerHillAPied();
        };

        static void CreerHillAPied()
        {
            int i = 0;
            foreach (var (cle, nom) in HillAPied)
            {
                bool existait = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/NPC/PnjEssai_{cle}.prefab");
                var prefab = PnjEssai(cle, nom, new[]
                {
                    ("Tu parles au chef, pas à moi.", new[] { "D'accord.", "…" }),
                    ("Quoi encore ?", new[] { "Rien.", "…" }),
                });
                var fiche = AssetDatabase.LoadAssetAtPath<ProfilPnj>($"Assets/Ranch/CreatorPersonnages/Essai_{cle}.asset");
                if (prefab && fiche && !existait)
                {
                    fiche.clan = Clan.Hill;
                    if (!fiche.tenueDeClan)
                        fiche.tenueDeClan = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Ranch/Prefabs/NPC/TenuesClans/TenueClan_Hill_{i % 4 + 1:00}.prefab");
                    fiche.Toucher();
                    EditorUtility.SetDirty(fiche);
                    AssetDatabase.SaveAssetIfDirty(fiche);
                }
                i++;
            }
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesRanch>(CheminReglages);
            if (reglages)
            {
                reglages.RemplirModelesPoulailler();
                AssetDatabase.SaveAssetIfDirty(reglages);
            }
            Debug.Log("Ranch : les Hill à pied (Cody, Wyatt, Travis et Clay Hill) : prefabs créés dans Prefabs/NPC ; à retoucher dans le créateur de personnages.");
        }
    }
}

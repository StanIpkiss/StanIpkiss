using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (on peut la relancer : ce qui est déjà fait est laissé tel quel) : met les poulaillers existants
    // à jour pour le ramassage des œufs. Chaque nid reçoit son collider et son mini-jeu (on vise le nid) ; les
    // versions précédentes sont retirées (mini-jeu sur la cabane, main). Le poulailler reçoit le foin et les
    // plumes qui recouvrent les œufs et l'œuf pondu par terre (si les liens sont vides). Crée aussi les prefabs
    // CouvertureNid, OeufAuSol (Prefabs/Poulailler) et Panier (Prefabs/Objets) s'ils n'existent pas.
    // Rien d'autre n'est touché.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Mettre à jour le ramassage des œufs des poulaillers")]
        public static void AjouterRamassageAuxPoulaillers()
        {
            var faits = new List<string>();
            var reglages = ChargerOuCreerReglages();
            if (!TrouverPrefab(PrefabCouverture)) faits.Add($"prefab {PrefabCouverture}");
            var couverture = PrefabModele(PrefabCouverture, ConstruireModeleCouverture, DossierPoulailler);
            if (!TrouverPrefab(PrefabOeufAuSol)) faits.Add($"prefab {PrefabOeufAuSol}");
            var oeufAuSol = PrefabModele(PrefabOeufAuSol, ConstruireModeleOeufAuSol, DossierPoulailler);
            if (!TrouverPrefab("Panier"))
            {
                PrefabModele("Panier", ConstruireModelePanier, DossierObjets);
                faits.Add("prefab Panier (Prefabs/Objets)");
            }

            foreach (var (nom, _, _) in Poulaillers)
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    var poulailler = contenu.GetComponent<Poulailler>();
                    if (!poulailler) return false;
                    var changements = new List<string>();
                    var cabane = contenu.transform.Find("Cabane");
                    if (cabane)
                    {
                        var ancien = cabane.GetComponent<RamassageOeufs>();
                        if (ancien)
                        {
                            Object.DestroyImmediate(ancien);
                            changements.Add("ramassage retiré de la cabane");
                        }
                        var main = cabane.Find("Main");
                        if (main)
                        {
                            Object.DestroyImmediate(main.gameObject);
                            changements.Add("main retirée");
                        }
                    }
                    var nids = new SerializedObject(poulailler).FindProperty("nids");
                    int ajoutes = 0;
                    for (int i = 0; i < nids.arraySize; i++)
                    {
                        var nid = nids.GetArrayElementAtIndex(i).objectReferenceValue as Transform;
                        if (!nid || nid.GetComponent<RamassageOeufs>()) continue;
                        AjouterRamassage(nid, reglages);
                        ajoutes++;
                    }
                    if (ajoutes > 0) changements.Add($"ramassage sur {ajoutes} nids");
                    if (!new SerializedObject(poulailler).FindProperty("modeleCouverture").objectReferenceValue)
                    {
                        Lier(poulailler, "modeleCouverture", couverture);
                        changements.Add("foin et plumes");
                    }
                    if (!new SerializedObject(poulailler).FindProperty("modeleOeufAuSol").objectReferenceValue)
                    {
                        Lier(poulailler, "modeleOeufAuSol", oeufAuSol);
                        changements.Add("œufs pondus par terre");
                    }
                    if (changements.Count == 0) return false;
                    faits.Add($"{nom} ({string.Join(", ", changements)})");
                    return true;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log(faits.Count == 0
                ? "Ranch : les poulaillers sont déjà à jour pour le ramassage des œufs, rien n'est touché."
                : $"Ranch : ramassage des œufs mis à jour : {string.Join(" ; ", faits)}.");
        }
    }
}

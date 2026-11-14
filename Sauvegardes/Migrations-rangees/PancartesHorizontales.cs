using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Menu « Ranch > Migrations > Chevaux : pancartes à l'horizontale » (relançable ; aussi dans « Mettre à jour les prefabs et les scènes ») : la fiche du cheval est horizontale
    // depuis le 2026-11-05, les panneaux accrochés (box, rond, carrière) le deviennent aussi, aux proportions de la fiche. Leur place dans les scènes ne change pas.
    public static partial class ConstructeurScene
    {
        [MenuItem("Ranch/Migrations/Chevaux : pancartes à l'horizontale")]
        public static void MettrePancartesALHorizontale()
        {
            int changes = 0;
            foreach (var nom in new[] { PrefabFicheCheval, PrefabPancarteRond, PrefabPancarteCarriere })
            {
                var prefab = TrouverPrefab(nom);
                if (!prefab) continue;
                ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
                {
                    bool change = AjusterPiece(contenu.transform, "Planchette", Vector3.zero, TaillePlanchetteFiche);
                    change |= AjusterPiece(contenu.transform, "Feuille", PlaceFeuilleFiche, TailleFeuilleFiche);
                    change |= AjusterPiece(contenu.transform, "Pince", PlacePinceFiche, TaillePinceFiche);
                    var prise = contenu.GetComponent<BoxCollider>();
                    if (prise && prise.size != TailleZonePriseFiche)
                    {
                        prise.size = TailleZonePriseFiche;
                        change = true;
                    }
                    if (change) changes++;
                    return change;
                });
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Ranch : pancartes à l'horizontale : {changes} prefab(s) modifié(s) sur 3.");
        }

        static bool AjusterPiece(Transform racine, string nom, Vector3 position, Vector3 taille)
        {
            var piece = racine.Find(nom);
            if (!piece || (piece.localPosition == position && piece.localScale == taille)) return false;
            piece.localPosition = position;
            piece.localScale = taille;
            return true;
        }
    }
}

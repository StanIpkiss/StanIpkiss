using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Migration (2026-12-07, Benjamin : « tu peux transformer la remorque à bétail en van ») : le prefab « Remorque » devient le van à bêtes
    // (ConstruireCaisseVan : porte arrière en rampe, parois, toit, 2 places côte à côte). Le timon, l'attache et les réglages du script
    // (distance d'accroche, poules…) sont gardés ; le plateau, les ridelles, les roues et les anciennes places sont remplacés.
    // Une copie du prefab part d'abord dans Sauvegardes/ (SauvegardeAvant). Relancée sur un van : rien n'est touché.
    public static partial class ConstructeurScene
    {
        [OutilRanch("Ranch/Migrations/Transformer la remorque à bétail en van")]
        public static void TransformerRemorqueEnVan()
        {
            var prefab = TrouverPrefab("Remorque");
            string chemin = prefab ? AssetDatabase.GetAssetPath(prefab) : null;
            if (string.IsNullOrEmpty(chemin) || !prefab.GetComponent<Remorque>())
            {
                Debug.LogError("Ranch : prefab « Remorque » (avec son script Remorque) introuvable, rien n'est touché.");
                return;
            }
            var reglages = new SerializedObject(prefab.GetComponent<Remorque>());
            if (reglages.FindProperty("porte").objectReferenceValue)
            {
                Debug.Log($"Ranch : {chemin} est déjà un van (il a sa porte), rien n'est touché.");
                return;
            }
            string copie = SauvegardeAvant.Faire("RemorqueEnVan", chemin);

            var racine = PrefabUtility.LoadPrefabContents(chemin);
            try
            {
                var remorque = racine.GetComponent<Remorque>();
                // ses matériaux d'avant : le plateau (plancher), les ridelles (parois), le timon (métal), les roues
                Material plancher = MateriauDePiece(racine, "Plateau"), paroi = MateriauDePiece(racine, "Ridelle"), metal = MateriauDePiece(racine, "Timon"), roues = MateriauDePiece(racine, "Roue");
                paroi = paroi ? paroi : plancher;
                for (int i = racine.transform.childCount - 1; i >= 0; i--)
                {
                    var enfant = racine.transform.GetChild(i);
                    if (System.Array.IndexOf(PiecesVan, enfant.name) >= 0) Object.DestroyImmediate(enfant.gameObject);
                }
                if (!racine.GetComponent<BoxCollider>()) racine.AddComponent<BoxCollider>();
                ConstruireCaisseVan(remorque, plancher, paroi, metal, roues);
                PrefabUtility.SaveAsPrefabAsset(racine, chemin);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(racine);
            }
            Debug.Log($"Ranch : {chemin} est devenu le van à bêtes (porte-rampe, 2 places côte à côte). Copie d'avant : {copie}.");
        }

        static Material MateriauDePiece(GameObject racine, string piece)
        {
            var t = racine.transform.Find(piece);
            var r = t ? t.GetComponent<Renderer>() : null;
            return r ? r.sharedMaterial : null;
        }
    }
}

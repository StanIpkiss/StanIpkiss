using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA GRANGE COMPACTE (2026-12-04, Benjamin : « la grange c'est un bâtiment ; sinon il y a juste un espace pour la brouette et pour le
    // foin » ; « fais le modèle compact »). Même système que la grange (composant Grange sur l'enfant « Stock » : le foin de Reed livré
    // dedans, la fourche, la brouette garée à côté, la sauvegarde), mais sans murs ni toit : le bac de foin et la place de la brouette,
    // environ 2 × 5 m au lieu de 8 × 13 m, pour qu'elle rentre à côté d'un pâturage, même sur le terrain de départ.
    // Prefab Ferme/GrangeCompacte, créé une fois (jamais écrasé) ; l'outil le met dans ReglagesRanch > Modele Grange : c'est lui que Reed
    // vend. L'ancienne grange (Ferme/Grange) n'est pas touchée.
    public static partial class ConstructeurScene
    {
        const string PrefabGrangeCompacte = "GrangeCompacte";

        [OutilRanch("Ranch/Ferme/Créer la grange compacte (vendue chez Reed)")]
        public static void CreerGrangeCompacte()
        {
            bool existait = TrouverPrefab(PrefabGrangeCompacte);
            var prefab = PrefabModele(PrefabGrangeCompacte, () => ConstruireModeleGrangeCompacte(CreerMateriaux(), ChargerOuCreerReglages()), DossierFerme);
            var grange = prefab ? prefab.GetComponentInChildren<Grange>(true) : null;
            var reglages = ChargerOuCreerReglages();
            if (grange && reglages.modeleGrange != grange)
            {
                Undo.RecordObject(reglages, "Grange compacte vendue chez Reed");
                reglages.modeleGrange = grange;
                EditorUtility.SetDirty(reglages);
            }
            AssetDatabase.SaveAssets();
            Selection.activeObject = prefab;
            EditorGUIUtility.PingObject(prefab);
            Debug.Log((existait ? "Ranch : la grange compacte existait déjà (pas touchée)" : $"Ranch : grange compacte créée dans {DossierPrefabs}/{DossierFerme}")
                      + " ; c'est elle que Reed vend maintenant (ReglagesRanch > Modele Grange).");
        }

        // Le repère « Stock » comme dans la grange (le bac vers -Z local, la brouette vers +Z, la caméra du mini-jeu depuis le côté), tourné
        // d'un quart de tour : le bac et la brouette s'alignent le long de X. Le tout est centré sur la racine (emprise au PC).
        static Transform ConstruireModeleGrangeCompacte(Materiaux m, ReglagesRanch reglages)
        {
            const float hauteurTas = 0.9f, bordTas = 0.8f;
            // le long du repère : du fond du bac (bordTas - 2,45) au bout de la planche de la brouette (2,3 + 0,8)
            const float debut = bordTas - 2.45f, fin = 2.3f + 0.8f, milieu = (debut + fin) / 2f;

            var racine = new GameObject(PrefabGrangeCompacte).transform;
            var repere = Vide("Stock", racine, new Vector3(-milieu, 0f, 0f));
            repere.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Le sol tassé sous le bac et la brouette : on voit la place que ça prend.
            Bloc(PrimitiveType.Cube, "Sol", repere, new Vector3(0f, 0.004f, milieu), new Vector3(2.4f, 0.008f, fin - debut + 0.4f), m.terre, false);

            // Le bac : quatre bords en bois ; le foin visible monte avec le stock (comme dans la grange).
            Bloc(PrimitiveType.Cube, "BordOuest", repere, new Vector3(0f, 0.5f, bordTas - 2.45f), new Vector3(1.8f, 1f, 0.1f), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "BordNord", repere, new Vector3(-0.85f, 0.5f, bordTas - 1.2f), new Vector3(0.1f, 1f, 2.4f), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "BordSud", repere, new Vector3(0.85f, 0.5f, bordTas - 1.2f), new Vector3(0.1f, 1f, 2.4f), m.boisRatelier);
            Bloc(PrimitiveType.Cube, "BordEst", repere, new Vector3(0f, 0.25f, bordTas + 0.05f), new Vector3(1.8f, 0.5f, 0.1f), m.boisRatelier);
            var niveau = Vide("NiveauStock", repere, new Vector3(0f, 0.02f, bordTas - 1.2f));
            Bloc(PrimitiveType.Cube, "Foin", niveau, new Vector3(0f, hauteurTas / 2f, 0f), new Vector3(1.6f, hauteurTas, 2.3f), m.foin);

            var emplacementBrouette = Vide("EmplacementBrouette", repere, new Vector3(0f, 0f, 2.3f));
            emplacementBrouette.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Bloc(PrimitiveType.Cube, "Planche", emplacementBrouette, new Vector3(0f, 0.012f, 0f), new Vector3(1.1f, 0.01f, 1.6f), m.boisSombre, false);

            var grange = ConstruireFourche<Grange>(m, reglages, repere, hauteurTas, bordTas, m.foin,
                limitesHauteur: new Vector2(0.2f, 1.6f), limitesDistance: new Vector2(1f, 3f),
                cadrage: new Vector3(-2.6f, 1.6f, 1f), vise: new Vector3(0f, 0.7f, 1f));
            Lier(grange, "niveauStock", niveau);
            Lier(grange, "emplacementBrouette", emplacementBrouette);
            return racine;
        }
    }
}

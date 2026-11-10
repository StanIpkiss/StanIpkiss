using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les exercices d'éducation du cheval (voir Docs/Education.md). Pour l'instant : la piste de l'arrêt glissé (prefab Chevaux/PisteArretGlisse),
    // posée dans la carrière. Créée une fois, jamais écrasée. Pour une carrière déjà posée : Migrations « Chevaux : exercice d'arrêt glissé ».
    public static partial class ConstructeurScene
    {
        const string PrefabPisteArretGlisse = "PisteArretGlisse", PrefabFicheCheval = "FicheCheval";
        // Dans la carrière : au milieu (X = 0, entre le cavaletti et le vertical), de l'entrée (Z = -9) vers le fond ; sur le sable (5 cm).
        static readonly Vector3 PisteDansCarriere = new Vector3(0f, 0.05f, -9f);

        // La piste (pas de collider : le cheval la traverse sans la sentir) : deux lignes sur les côtés, la ligne de départ, des repères tous les
        // 5 m, la zone cible (une bande dorée bordée de deux piquets de chaque côté) et sa ligne de fond.
        static Transform ConstruireModelePisteArretGlisse()
        {
            var r = new GameObject(PrefabPisteArretGlisse).transform;
            const float longueur = 18f, largeur = 4f;
            var blanc = MateriauExistant("LignePiste", new Color(0.97f, 0.97f, 0.95f));
            var dore = MateriauExistant("ZoneArret", new Color(0.88f, 0.7f, 0.2f));
            var rouge = MateriauExistant("BarreRouge", new Color(0.75f, 0.12f, 0.1f));
            var piquet = MateriauExistant("PiquetPiste", new Color(0.95f, 0.5f, 0.1f));
            const float e = 0.012f;

            foreach (float cote in new[] { -1f, 1f })
                Bloc(PrimitiveType.Cube, "Bord", r, new Vector3(cote * largeur / 2f, e / 2f, longueur / 2f), new Vector3(0.1f, e, longueur), blanc, false);
            Bloc(PrimitiveType.Cube, "Depart", r, new Vector3(0f, e / 2f, 0f), new Vector3(largeur, e, 0.15f), blanc, false);
            for (float z = 5f; z < 13f; z += 5f)
                Bloc(PrimitiveType.Cube, "Repere", r, new Vector3(0f, e / 2f, z), new Vector3(0.6f, e, 0.08f), blanc, false);

            // La zone cible : 13 à 16,5 m.
            const float debut = 13f, fin = 16.5f;
            Bloc(PrimitiveType.Cube, "Zone", r, new Vector3(0f, e / 2f + 0.002f, (debut + fin) / 2f), new Vector3(largeur - 0.12f, e, fin - debut), dore, false);
            Bloc(PrimitiveType.Cube, "FinDeZone", r, new Vector3(0f, e / 2f + 0.004f, fin), new Vector3(largeur, e, 0.15f), rouge, false);
            foreach (float z in new[] { debut, fin })
                foreach (float cote in new[] { -1f, 1f })
                    Bloc(PrimitiveType.Cylinder, "Piquet", r, new Vector3(cote * (largeur / 2f + 0.15f), 0.3f, z), new Vector3(0.12f, 0.3f, 0.12f), piquet, false);

            r.gameObject.AddComponent<ExerciceArretGlisse>();
            return r;
        }

        // Les panneaux de fiche (box, rond, carrière) : à l'horizontale, aux proportions de la fiche du cheval (voir aussi PancartesHorizontales).
        static readonly Vector3 TaillePlanchetteFiche = new Vector3(0.55f, 0.35f, 0.03f), PlaceFeuilleFiche = new Vector3(0f, -0.015f, 0.018f), TailleFeuilleFiche = new Vector3(0.49f, 0.28f, 0.006f);
        static readonly Vector3 PlacePinceFiche = new Vector3(0f, 0.16f, 0.025f), TaillePinceFiche = new Vector3(0.16f, 0.05f, 0.025f), TailleZonePriseFiche = new Vector3(0.9f, 0.7f, 0.4f);

        // Le porte-fiche d'un box : une planchette en bois, une feuille blanche et une pince (face à +Z, vers l'allée). Sa zone de visée est large.
        static Transform ConstruireModeleFicheCheval()
        {
            var r = new GameObject(PrefabFicheCheval).transform;
            var bois = MateriauExistant("BoisFiche", new Color(0.5f, 0.34f, 0.2f));
            var papier = MateriauExistant("PapierFiche", new Color(0.95f, 0.94f, 0.88f));
            var metal = MateriauExistant("MetalEtrier", new Color(0.62f, 0.62f, 0.64f));
            Bloc(PrimitiveType.Cube, "Planchette", r, Vector3.zero, TaillePlanchetteFiche, bois, false);
            Bloc(PrimitiveType.Cube, "Feuille", r, PlaceFeuilleFiche, TailleFeuilleFiche, papier, false);
            Bloc(PrimitiveType.Cube, "Pince", r, PlacePinceFiche, TaillePinceFiche, metal, false);
            var prise = r.gameObject.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0f, 0.1f);
            prise.size = TailleZonePriseFiche;
            r.gameObject.AddComponent<FicheCheval>();
            return r;
        }

        // La fiche sur la façade du box, à gauche de la porte (côté allée). Rien si le box en a déjà une.
        static void AjouterFicheDeBox(Transform box, GameObject prefabFiche)
        {
            if (box.Find(PrefabFicheCheval)) return;
            const float porte = 0.9f;
            float bord = LargeurBox / 2f - 0.1f;
            var fiche = (GameObject)PrefabUtility.InstantiatePrefab(prefabFiche, box);
            fiche.transform.SetLocalPositionAndRotation(new Vector3(-(porte + (bord - porte) / 2f), 1.6f, ProfondeurBox / 2f + 0.1f), Quaternion.identity);
        }

        // Les box d'avant la fiche : leur prefab la reçoit (les écuries qui les contiennent la montrent aussitôt).
        static bool AjouterFichesAuxBox()
        {
            var box = TrouverPrefab(PrefabBoxEcurie);
            if (!box) return false;
            var fiche = PrefabModele(PrefabFicheCheval, ConstruireModeleFicheCheval, DossierChevaux);
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(box), contenu =>
            {
                if (contenu.transform.Find(PrefabFicheCheval)) return false;
                AjouterFicheDeBox(contenu.transform, fiche);
                change = true;
                return true;
            });
            return change;
        }

        // La piste dans la carrière (son prefab), si elle n'y est pas.
        static bool AjouterPisteArretGlisse()
        {
            var carriere = TrouverPrefab(PrefabCarriere);
            if (!carriere) return false;
            var piste = PrefabModele(PrefabPisteArretGlisse, ConstruireModelePisteArretGlisse, DossierChevaux);
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(carriere), contenu =>
            {
                if (contenu.transform.Find(PrefabPisteArretGlisse)) return false;
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(piste, contenu.transform);
                instance.transform.SetLocalPositionAndRotation(PisteDansCarriere, Quaternion.identity);
                change = true;
                return true;
            });
            return change;
        }

        [MenuItem("Ranch/Migrations/Chevaux : exercice d'arrêt glissé et fiches des box")]
        public static void AjouterExerciceArretGlisse()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            bool change = false;
            if (TrouverPrefab(PrefabCarriere)) change |= AjouterPisteArretGlisse();
            else Debug.LogWarning("Ranch : pas de carrière : lance d'abord « Carrière et cheval (bac à sable) » pour la piste.");
            change |= AjouterFichesAuxBox();
            AssetDatabase.SaveAssets();
            Debug.Log(change ? "Ranch : piste de l'arrêt glissé dans la carrière et fiche du cheval à chaque box (prefabs Chevaux/PisteArretGlisse et FicheCheval). Elles apparaissent dans les scènes."
                             : "Ranch : la piste et les fiches sont déjà en place.");
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le rond de débourrage (prefab Chevaux/RondDebourrage : un enclos de douze côtés, de 4 m chacun, avec sa barrière, sur un sol de sable) et, pour essayer
    // l'approche, un cheval à débourrer posé dedans dans le bac à sable. Voir Docs/Elevage.md. Prefab créé une fois, jamais écrasé.
    // Pour un bac à sable déjà construit : Migrations « Chevaux : rond de débourrage et approche (bac à sable) ».
    public static partial class ConstructeurScene
    {
        const string PrefabRondDebourrage = "RondDebourrage", NomChevalAApprocher = "ChevalADebourrer";
        const int CotesDuRond = 12;
        // À l'est des pâturages et au nord des zones d'essai de la saleté (boue et terre), dans le bac à sable.
        static readonly Vector3 PositionRondBac = new Vector3(22f, 0f, 56f);

        // Un rond de douze côtés dont chacun fait la largeur d'une barrière : le rayon vient de là. Le premier côté est l'ouverture, fermée par une barrière.
        static float RayonDuRond => LargeurPortail / (2f * Mathf.Sin(Mathf.PI / CotesDuRond));

        static Transform ConstruireModeleRondDebourrage(Materiaux m)
        {
            var r = new GameObject(PrefabRondDebourrage).transform;
            float rayon = RayonDuRond;
            // Le sol : un disque de sable (SolPoussiereux : les sabots soulèvent la poussière), un peu plus bas que la clôture.
            var sable = MateriauExistant("SableArene", new Color(0.78f, 0.66f, 0.48f));
            var sol = Bloc(PrimitiveType.Cylinder, "Sable", r, new Vector3(0f, 0.025f, 0f), new Vector3(2f * rayon - 0.3f, 0.025f, 2f * rayon - 0.3f), sable);
            sol.AddComponent<SolPoussiereux>();

            // La clôture : onze côtés pleins (lisses et poteaux), et le douzième est l'ouverture : deux grands poteaux et la barrière.
            var coins = new Vector3[CotesDuRond];
            for (int i = 0; i < CotesDuRond; i++)
            {
                float angle = (i + 0.5f) * 2f * Mathf.PI / CotesDuRond;
                coins[i] = new Vector3(Mathf.Sin(angle) * rayon, 0f, Mathf.Cos(angle) * rayon);
            }
            for (int i = 1; i < CotesDuRond; i++) Troncon(r, coins[i], coins[(i + 1) % CotesDuRond], m.cloture);
            Bloc(PrimitiveType.Cube, "PoteauBarriere", r, coins[0] + Vector3.up * 1.1f, new Vector3(0.25f, 2.2f, 0.25f), m.boisSombre);
            Bloc(PrimitiveType.Cube, "PoteauBarriere", r, coins[1] + Vector3.up * 1.1f, new Vector3(0.25f, 2.2f, 0.25f), m.boisSombre);
            // La barrière (prefab Barriere) : gonds sur le poteau du côté 1, battant vers le côté 0.
            AjouterBarriereOuverture(r, coins[1], coins[1] - coins[0]);

            var rond = r.gameObject.AddComponent<RondDebourrage>();
            Regler(rond, "rayon", p => p.floatValue = rayon);
            AjouterPancarteAuRond(r, PrefabModele(PrefabPancarteRond, ConstruireModelePancarteRond, DossierChevaux));
            return r;
        }

        const string PrefabPancarteRond = "PancarteRond";

        // La pancarte du rond (prefab Chevaux/PancarteRond) : une planchette, une feuille et une pince, comme la fiche d'un box (face à +Z, vers le centre du rond).
        static Transform ConstruireModelePancarteRond() => ModelePancarteEnclos(PrefabPancarteRond);

        // Le même panneau pour la carrière (prefab Chevaux/PancarteCarriere, même script PancarteRond : il cherche son enclos, ici la Carriere).
        const string PrefabPancarteCarriere = "PancarteCarriere";
        static Transform ConstruireModelePancarteCarriere() => ModelePancarteEnclos(PrefabPancarteCarriere);

        static Transform ModelePancarteEnclos(string nom)
        {
            var r = new GameObject(nom).transform;
            var bois = MateriauExistant("BoisFiche", new Color(0.5f, 0.34f, 0.2f));
            var papier = MateriauExistant("PapierFiche", new Color(0.95f, 0.94f, 0.88f));
            var metal = MateriauExistant("MetalEtrier", new Color(0.62f, 0.62f, 0.64f));
            Bloc(PrimitiveType.Cube, "Planchette", r, Vector3.zero, new Vector3(0.42f, 0.55f, 0.03f), bois, false);
            Bloc(PrimitiveType.Cube, "Feuille", r, new Vector3(0f, -0.02f, 0.018f), new Vector3(0.34f, 0.44f, 0.006f), papier, false);
            Bloc(PrimitiveType.Cube, "Pince", r, new Vector3(0f, 0.25f, 0.025f), new Vector3(0.16f, 0.05f, 0.025f), metal, false);
            var prise = r.gameObject.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, 0f, 0.1f);
            prise.size = new Vector3(0.8f, 0.9f, 0.4f);
            r.gameObject.AddComponent<PancarteRond>();
            return r;
        }

        // Sur la lisse du haut, côté intérieur, sur le côté qui touche le poteau des gonds, à 1 m de lui (Benjamin, 2026-10-30, capture à l'appui). Déjà là :
        // remise à cette place.
        static void AjouterPancarteAuRond(Transform rond, GameObject prefab)
        {
            float rayon = RayonDuRond;
            Vector3 Coin(int i)
            {
                float angle = (i + 0.5f) * 2f * Mathf.PI / CotesDuRond;
                return new Vector3(Mathf.Sin(angle) * rayon, 0f, Mathf.Cos(angle) * rayon);
            }
            Vector3 gonds = Coin(1), suivant = Coin(2);
            Vector3 point = gonds + (suivant - gonds).normalized * 1f;
            // Vers l'intérieur, perpendiculaire à la lisse.
            Vector3 dedans = Vector3.Cross(Vector3.up, (suivant - gonds).normalized);
            if (Vector3.Dot(dedans, -point) < 0f) dedans = -dedans;
            var pancarte = rond.Find(PrefabPancarteRond);
            if (!pancarte) pancarte = ((GameObject)PrefabUtility.InstantiatePrefab(prefab, rond)).transform;
            pancarte.SetLocalPositionAndRotation(point + dedans * 0.06f + Vector3.up * 1f, Quaternion.LookRotation(dedans));
        }

        // Le rond déjà fait : son prefab reçoit la pancarte (les scènes qui le contiennent la montrent aussitôt).
        [MenuItem("Ranch/Migrations/Chevaux : pancarte du rond de débourrage")]
        public static void AjouterPancarteRond()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            var prefabRond = TrouverPrefab(PrefabRondDebourrage);
            if (!prefabRond)
            {
                Debug.LogWarning("Ranch : pas de prefab RondDebourrage : lance d'abord « Chevaux : rond de débourrage et approche ».");
                return;
            }
            var pancarte = PrefabModele(PrefabPancarteRond, ConstruireModelePancarteRond, DossierChevaux);
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefabRond), contenu =>
            {
                var avant = contenu.transform.Find(PrefabPancarteRond);
                Vector3 position = avant ? avant.localPosition : Vector3.positiveInfinity;
                AjouterPancarteAuRond(contenu.transform, pancarte);
                change = (contenu.transform.Find(PrefabPancarteRond).localPosition - position).sqrMagnitude > 1e-6f;
                return change;
            });
            AssetDatabase.SaveAssets();
            Debug.Log(change ? "Ranch : pancarte sur la clôture du rond de débourrage, près du poteau des gonds (prefab Chevaux/PancarteRond). Elle apparaît dans les scènes."
                             : "Ranch : la pancarte du rond est déjà à sa place.");
        }

        // Le rond et un cheval à débourrer dedans, dans la scène ouverte (le bac à sable), s'ils n'y sont pas ; « faits » reçoit ce qui est posé.
        static void PoserRondDebourrage(List<string> faits)
        {
            var m = CreerMateriaux();
            var rond = TrouverDansScene(t => t.name == PrefabRondDebourrage && !t.parent);
            if (!rond)
            {
                rond = InstancierPrefab(PrefabRondDebourrage, () => ConstruireModeleRondDebourrage(m), PositionRondBac, Quaternion.identity, DossierChevaux);
                rond.name = PrefabRondDebourrage;
                faits.Add("rond de débourrage");
            }
            if (!TrouverDansScene(t => t.name == NomChevalAApprocher))
            {
                var cheval = InstancierPrefab(PrefabCheval, ConstruireModeleChevalMonte, rond.TransformPoint(new Vector3(0f, 0.05f, 2.5f)), Quaternion.identity, DossierChevaux);
                cheval.name = NomChevalAApprocher;
                // Un cheval sauvage (règle de Benjamin, 2026-10-29 : les chevaux achetés sont débourrés, les sauvages se débourreront au lasso) : il ne se laisse
                // pas approcher.
                var sauvage = cheval.GetComponent<BeteSauvage>();
                if (sauvage) Regler(sauvage, "sauvage", p => p.boolValue = true);
                faits.Add("cheval sauvage dans le rond");
            }
        }

        const string PrefabBrosse = "Brosse";

        // La brosse (prefab Objets/Brosse) : un dos de bois, des poils, une sangle de cuir ; les poils vers l'avant quand on la tient devant soi.
        static Transform ConstruireModeleBrosse(Materiaux m)
        {
            var poils = MateriauExistant("PoilsBrosse", new Color(0.8f, 0.72f, 0.55f));
            var cuir = MateriauExistant("CuirSelleSombre", new Color(0.28f, 0.17f, 0.1f));
            var racine = new GameObject(PrefabBrosse);
            var r = racine.transform;
            Bloc(PrimitiveType.Cube, "Dos", r, new Vector3(0f, 0f, -0.02f), new Vector3(0.24f, 0.09f, 0.04f), m.boisRatelier, false);
            Bloc(PrimitiveType.Cube, "Poils", r, new Vector3(0f, 0f, 0.02f), new Vector3(0.22f, 0.07f, 0.04f), poils, false);
            Bloc(PrimitiveType.Cube, "Sangle", r, new Vector3(0f, 0f, -0.045f), new Vector3(0.14f, 0.03f, 0.012f), cuir, false);

            // Plus grande qu'elle : facile à viser par terre.
            var prise = racine.AddComponent<BoxCollider>();
            prise.size = new Vector3(0.32f, 0.16f, 0.16f);

            var brosse = racine.AddComponent<Brosse>();
            Lier(brosse, "prise", prise);
            Regler(brosse, "positionEnMain", p => p.vector3Value = new Vector3(0.25f, -0.22f, 0.55f));
            Lier(brosse, "image", Photographier(racine, PrefabBrosse, copie => copie.transform.rotation = Quaternion.Euler(20f, 30f, 0f)));
            return r;
        }

        // Le pelage sur le prefab du cheval (tous les chevaux l'ont, avec les valeurs par défaut ; sa texture et son matériau sont dessinés par le jeu) ; vrai si quelque chose a changé.
        // Un ancien composant « Missing » (un essai précédent) est retiré d'abord.
        static bool AjouterPelageAuCheval()
        {
            var prefab = TrouverPrefab(PrefabCheval);
            if (!prefab) return false;
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                change = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(contenu) > 0;
                if (!contenu.GetComponent<Pelage>())
                {
                    contenu.AddComponent<Pelage>();
                    change = true;
                }
                return change;
            });
            return change;
        }

        [MenuItem("Ranch/Migrations/Chevaux : soins du débourrage et brosse (bac à sable)")]
        public static void AjouterSoinsDebourrage()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            if (EditorSceneManager.GetActiveScene().path != CheminBacASable)
            {
                Debug.LogWarning($"Ranch : ouvre le bac à sable ({CheminBacASable}) avant cette migration.");
                return;
            }
            var faits = new List<string>();
            if (AjouterPelageAuCheval()) faits.Add("pelage et touffes emmêlées sur le prefab Cheval");
            var rond = TrouverDansScene(t => t.name == PrefabRondDebourrage && !t.parent);
            if (!rond)
                Debug.LogWarning("Ranch : pas de rond de débourrage dans cette scène (lance d'abord « Chevaux : rond de débourrage et approche »), la brosse n'est pas posée.");
            else if (!TrouverDansScene(t => t.name == PrefabBrosse && !t.parent))
            {
                var m = CreerMateriaux();
                // À plat sur le sable, poils vers le bas, dans le rond.
                var brosse = InstancierPrefab(PrefabBrosse, () => ConstruireModeleBrosse(m), rond.TransformPoint(new Vector3(2f, 0.07f, -1f)), Quaternion.Euler(90f, 0f, 0f), DossierObjets);
                brosse.name = PrefabBrosse;
                faits.Add("brosse dans le rond");
            }
            if (faits.Count == 0)
            {
                Debug.Log("Ranch : les soins du débourrage sont déjà en place, rien n'est ajouté.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : {string.Join(", ", faits)}. Enregistre la scène.");
        }

        [MenuItem("Ranch/Migrations/Chevaux : rond de débourrage et approche (bac à sable)")]
        public static void AjouterRondDebourrage()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            if (EditorSceneManager.GetActiveScene().path != CheminBacASable)
            {
                Debug.LogWarning($"Ranch : ouvre le bac à sable ({CheminBacASable}) avant cette migration.");
                return;
            }
            var faits = new List<string>();
            PoserRondDebourrage(faits);
            if (faits.Count == 0)
            {
                Debug.Log("Ranch : le rond de débourrage et son cheval sont déjà dans le bac à sable, rien n'est ajouté.");
                return;
            }
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"Ranch : {string.Join(", ", faits)} (en {PositionRondBac}). Enregistre la scène.");
        }
    }
}

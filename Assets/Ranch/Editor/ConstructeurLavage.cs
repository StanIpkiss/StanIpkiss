using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le poste de lavage de l'écurie : un enrouleur de tuyau contre le mur d'entrée, le pistolet du tuyau (prefab Objets/TuyauArrosage, un objet
    // qu'on prend) et le mini-jeu de lavage (prefab Chevaux/PosteLavage regroupe le tout, voir PosteLavage et LavageCheval). Créés une fois,
    // jamais écrasés. Pour une écurie déjà construite : Migrations « Chevaux : tuyau d'arrosage de l'écurie ».
    public static partial class ConstructeurScene
    {
        const string PrefabTuyauArrosage = "TuyauArrosage", PrefabPosteLavage = "PosteLavage";
        // Les zones où on vise le pistolet (accroché, ou par terre) et l'enrouleur (pour le ranger) : larges, faciles à viser.
        static readonly Vector3 PriseTuyau = new Vector3(0.32f, 0.36f, 0.6f), PriseRangement = new Vector3(1.2f, 1.2f, 0.8f);

        // La zone de l'enrouleur où [E], tuyau en main, le range (RangementTuyau). Rien si le poste l'a déjà.
        static void AjouterRangement(Transform poste)
        {
            if (poste.Find("Rangement")) return;
            var zone = Vide("Rangement", poste, new Vector3(0.1f, 1.2f, 0.3f));
            var prise = zone.gameObject.AddComponent<BoxCollider>();
            prise.size = PriseRangement;
            zone.gameObject.AddComponent<RangementTuyau>();
        }

        // Le poste d'avant le rangement à la main : son prefab reçoit la zone de l'enrouleur.
        static bool AjouterRangementAuPoste(GameObject poste)
        {
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(poste), contenu =>
            {
                if (contenu.transform.Find("Rangement")) return false;
                AjouterRangement(contenu.transform);
                change = true;
                return true;
            });
            return change;
        }

        // Le pistolet : un corps, une poignée, une buse (son +Z est la direction du jet ; le pivot est à la poignée).
        static void ConstruirePistolet(Transform parent, Material metal)
        {
            var plastique = MateriauExistant("PlastiquePistolet", new Color(0.9f, 0.5f, 0.1f));
            var noir = MateriauExistant("CaoutchoucPistolet", new Color(0.1f, 0.1f, 0.1f));
            Bloc(PrimitiveType.Cube, "Corps", parent, new Vector3(0f, 0f, 0.07f), new Vector3(0.05f, 0.06f, 0.2f), plastique, false);
            Bloc(PrimitiveType.Cube, "Poignee", parent, new Vector3(0f, -0.075f, 0.02f), new Vector3(0.04f, 0.1f, 0.05f), noir, false);
            var buse = Bloc(PrimitiveType.Cylinder, "Buse", parent, new Vector3(0f, 0f, 0.2f), new Vector3(0.03f, 0.05f, 0.03f), metal, false);
            buse.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var raccord = Bloc(PrimitiveType.Cylinder, "Raccord", parent, new Vector3(0f, 0f, -0.05f), new Vector3(0.03f, 0.03f, 0.03f), metal, false);
            raccord.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }

        // L'objet qu'on prend : le pistolet, dans les mains (le tuyau est dessiné par PosteLavage).
        static Transform ConstruireModeleTuyauArrosage(Materiaux m)
        {
            var racine = new GameObject(PrefabTuyauArrosage);
            var r = racine.transform;
            ConstruirePistolet(r, m.metal);
            // Plus grand que lui : facile à viser accroché au mur.
            var prise = racine.AddComponent<BoxCollider>();
            prise.center = new Vector3(0f, -0.03f, 0.1f);
            prise.size = PriseTuyau;
            var tuyau = racine.AddComponent<TuyauArrosage>();
            Lier(tuyau, "prise", prise);
            Regler(tuyau, "positionEnMain", p => p.vector3Value = new Vector3(0.25f, -0.2f, 0.5f));
            Lier(tuyau, "image", Photographier(racine, PrefabTuyauArrosage, copie => copie.transform.rotation = Quaternion.Euler(0f, 55f, 0f)));
            return r;
        }

        // Le poste : un enrouleur contre le mur (son dos est en -Z : le poste se pose face à la pièce), le pistolet sur son bras, la ligne du
        // tuyau, et le mini-jeu « Lavage » (son pistolet de jeu, caché au repos).
        static Transform ConstruireModelePosteLavage(Materiaux m, ReglagesRanch reglages)
        {
            var r = new GameObject(PrefabPosteLavage).transform;
            var vert = MateriauExistant("TuyauArrosageVert", new Color(0.12f, 0.45f, 0.2f));
            Bloc(PrimitiveType.Cube, "Plaque", r, new Vector3(0f, 1.3f, 0.02f), new Vector3(0.7f, 0.8f, 0.04f), m.boisRatelier, false);
            var tambour = Bloc(PrimitiveType.Cylinder, "Tambour", r, new Vector3(0f, 1.3f, 0.12f), new Vector3(0.34f, 0.07f, 0.34f), m.metal, false);
            tambour.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var bobine = Bloc(PrimitiveType.Cylinder, "Bobine", r, new Vector3(0f, 1.3f, 0.14f), new Vector3(0.5f, 0.06f, 0.5f), vert, false);
            bobine.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Bloc(PrimitiveType.Cube, "Manivelle", r, new Vector3(0.12f, 1.3f, 0.25f), new Vector3(0.22f, 0.03f, 0.03f), m.metal, false);
            Bloc(PrimitiveType.Cube, "Bras", r, new Vector3(0.45f, 1.0f, 0.12f), new Vector3(0.04f, 0.04f, 0.22f), m.metal, false);
            var ancrage = Vide("Ancrage", r, new Vector3(0f, 1.3f, 0.24f));

            // La ligne du tuyau (ses points sont posés à chaque image par PosteLavage).
            var tuyauLigne = Vide("Tuyau", r, Vector3.zero).gameObject.AddComponent<LineRenderer>();
            tuyauLigne.sharedMaterial = Materiau("TuyauArrosage", new Color(0.12f, 0.45f, 0.2f), true);
            tuyauLigne.widthMultiplier = 0.04f;
            tuyauLigne.numCapVertices = 3;
            tuyauLigne.numCornerVertices = 3;
            tuyauLigne.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tuyauLigne.useWorldSpace = true;
            tuyauLigne.positionCount = 2;
            tuyauLigne.SetPosition(0, r.TransformPoint(0f, 1.3f, 0.24f));
            tuyauLigne.SetPosition(1, r.TransformPoint(0.45f, 1.06f, 0.12f));

            // Le pistolet qu'on prend, sur son bras.
            var objet = PrefabModele(PrefabTuyauArrosage, () => ConstruireModeleTuyauArrosage(m), DossierObjets);
            var tuyau = (GameObject)PrefabUtility.InstantiatePrefab(objet, r);
            tuyau.transform.SetLocalPositionAndRotation(new Vector3(0.45f, 1.06f, 0.1f), Quaternion.identity);

            // Le mini-jeu : son propre pistolet, qui bouge pendant le lavage.
            var lavage = Vide("Lavage", r, Vector3.zero);
            var pistolet = Vide("Pistolet", lavage, Vector3.zero);
            ConstruirePistolet(pistolet, m.metal);
            var composant = lavage.gameObject.AddComponent<LavageCheval>();
            Lier(composant, "reglages", reglages);
            Lier(composant, "pistolet", pistolet);
            var particules = AssetDatabase.LoadAssetAtPath<Material>(CheminMateriauParticules);
            if (particules) Lier(composant, "materielJet", particules);

            AjouterRangement(r);
            var poste = r.gameObject.AddComponent<PosteLavage>();
            Lier(poste, "ancrage", ancrage);
            Lier(poste, "ligne", tuyauLigne);
            return r;
        }

        // Le poste contre le mur d'entrée de l'écurie, à gauche de la porte, face à l'intérieur. Rien si l'écurie en a déjà un.
        static void AjouterPosteLavage(Transform ecurie, GameObject prefabPoste)
        {
            if (ecurie.Find(PrefabPosteLavage)) return;
            var poste = (GameObject)PrefabUtility.InstantiatePrefab(prefabPoste, ecurie);
            poste.transform.SetLocalPositionAndRotation(new Vector3(-3.6f, 0f, LongueurEcurie / 2f), Quaternion.Euler(0f, 180f, 0f));
        }

        // Les colliders du pistolet et de l'enrouleur d'avant : plus grands (seulement s'ils ont gardé leur taille de départ).
        static bool AgrandirPrisesDuTuyau(GameObject poste)
        {
            bool change = false;
            var pistolet = TrouverPrefab(PrefabTuyauArrosage);
            if (pistolet)
                ModifierPrefab(AssetDatabase.GetAssetPath(pistolet), contenu =>
                {
                    var prise = contenu.GetComponent<BoxCollider>();
                    if (!prise || (prise.size - new Vector3(0.14f, 0.22f, 0.36f)).sqrMagnitude > 0.0001f) return false;
                    prise.center = new Vector3(0f, -0.03f, 0.1f);
                    prise.size = PriseTuyau;
                    change = true;
                    return true;
                });
            ModifierPrefab(AssetDatabase.GetAssetPath(poste), contenu =>
            {
                var zone = contenu.transform.Find("Rangement");
                var prise = zone ? zone.GetComponent<BoxCollider>() : null;
                if (!prise || (prise.size - new Vector3(0.95f, 0.95f, 0.36f)).sqrMagnitude > 0.0001f) return false;
                zone.localPosition = new Vector3(0.1f, 1.2f, 0.3f);
                prise.size = PriseRangement;
                change = true;
                return true;
            });
            return change;
        }

        // La paille des box, plus basse : à fleur de la dalle de l'écurie (le tuyau, posé sur le sol, passait dessous). Seulement si la paille a
        // gardé sa hauteur de départ.
        static bool AplatirPailleDesBox()
        {
            var prefab = TrouverPrefab(PrefabBoxEcurie);
            if (!prefab) return false;
            bool change = false;
            ModifierPrefab(AssetDatabase.GetAssetPath(prefab), contenu =>
            {
                var paille = contenu.transform.Find("Paille");
                if (!paille || Mathf.Abs(paille.localPosition.y - 0.05f) > 0.001f || Mathf.Abs(paille.localScale.y - 0.04f) > 0.001f) return false;
                paille.localPosition = new Vector3(paille.localPosition.x, 0.02f, paille.localPosition.z);
                paille.localScale = new Vector3(paille.localScale.x, 0.03f, paille.localScale.z);
                change = true;
                return true;
            });
            return change;
        }

        [MenuItem("Ranch/Migrations/Chevaux : tuyau d'arrosage de l'écurie")]
        public static void AjouterTuyauArrosage()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Ranch : quitte le mode Play avant cette migration.");
                return;
            }
            var ecurie = TrouverPrefab(PrefabEcurie);
            if (!ecurie)
            {
                Debug.LogWarning("Ranch : pas d'écurie : lance d'abord « Chevaux : l'écurie, les portes et l'entretien ».");
                return;
            }
            var m = CreerMateriaux();
            var reglages = ChargerOuCreerReglages();
            var poste = PrefabModele(PrefabPosteLavage, () => ConstruireModelePosteLavage(m, reglages), DossierChevaux);
            bool change = AplatirPailleDesBox();
            change |= AgrandirPrisesDuTuyau(poste);
            change |= RendreBoueLisible();
            change |= AjouterRangementAuPoste(poste);
            ModifierPrefab(AssetDatabase.GetAssetPath(ecurie), contenu =>
            {
                if (contenu.transform.Find(PrefabPosteLavage)) return false;
                AjouterPosteLavage(contenu.transform, poste);
                change = true;
                return true;
            });
            AssetDatabase.SaveAssets();
            Debug.Log(change ? "Ranch : poste de lavage (enrouleur, tuyau, pistolet) à jour dans le prefab de l'écurie, paille des box à fleur du sol, enrouleur où ranger le tuyau, texture de boue lisible (lavage à l'endroit exact du jet) : il apparaît dans les scènes. Enregistre-les si besoin."
                             : "Ranch : l'écurie a déjà son poste de lavage, à jour.");
        }
    }
}

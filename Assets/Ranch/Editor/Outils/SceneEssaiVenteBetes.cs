using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI DE LA VENTE DES BÊTES (2026-12-07, Benjamin : « fais une scène séparée ; on travaille les bêtes pour qu'on puisse
    // les prendre pour les livrer, puis comment on les livre ») : Assets/Ranch/Scenes/Essais/VenteBetes.unity (générée : rien de Benjamin
    // dedans), sur le sol des essais (100 × 100 m, tout dans ±45 m) :
    //  - au sud, TON PÂTURAGE (niveau 3) : 3 taureaux et 3 vaches (une prête « Excellent », une prête « Supérieur », une pas prête),
    //    réglés au Play d'après les paliers du boucher (EssaiVenteBetes) ;
    //  - devant, TON PICK-UP (le vrai, PickUp4x4) et le VAN à bêtes (le prefab « Remorque ») juste derrière lui, pas accroché ;
    //  - au nord, une rue ; LE BOUCHER (ouest) et L'ABATTOIR (est), chacun avec son ENCLOS DE VENTE devant lui ;
    //  - John entre le pâturage et le pick-up.
    // « TOUT LANCER : la vente des bêtes » : la scène (faite une fois, puis rouverte), Play. État : inspecteur de « Essai de la vente des
    // bêtes » ; journal Logs/Tests/vente_betes.txt.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiVenteBetes = "Assets/Ranch/Scenes/Essais/VenteBetes.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : la vente des bêtes")]
        static void ToutLancerVenteBetes()
        {
            if (ApresLePlay(ToutLancerVenteBetes)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            VanAJour();
            if (File.Exists(CheminEssaiVenteBetes)) EditorSceneManager.OpenScene(CheminEssaiVenteBetes);
            if ((!File.Exists(CheminEssaiVenteBetes) || !Object.FindAnyObjectByType<EssaiVenteBetes>()) && !ConstruireEssaiVenteBetes()) return;
            var essai = Object.FindAnyObjectByType<EssaiVenteBetes>();
            if (essai) Selection.activeGameObject = essai.gameObject;
            Debug.Log("Ranch : vente des bêtes : Play. Tes bêtes sont au pâturage (sud), ton pick-up et la remorque devant ; le boucher et l'abattoir " +
                      "au nord, avec leur enclos de vente. État : inspecteur de « Essai de la vente des bêtes » ; journal Logs/Tests/vente_betes.txt.");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène de la vente des bêtes")]
        static void RefaireEssaiVenteBetes()
        {
            if (ApresLePlay(RefaireEssaiVenteBetes)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            VanAJour();
            ConstruireEssaiVenteBetes();
        }

        // (2026-12-07) la remorque à bétail encore sans porte : elle devient le van d'abord (migration « Transformer la remorque à bétail en
        // van », copie d'avant dans Sauvegardes/) ; la remorque de la scène est une instance du prefab, elle suit.
        static void VanAJour()
        {
            var prefab = TrouverPrefab("Remorque");
            var remorque = prefab ? prefab.GetComponent<Remorque>() : null;
            if (remorque && !new SerializedObject(remorque).FindProperty("porte").objectReferenceValue) TransformerRemorqueEnVan();
        }

        static bool ConstruireEssaiVenteBetes()
        {
            if (!TrouverPrefab("Vache") || !TrouverPrefab("Taureau") || !TrouverPrefab(NomPrefabTerrain(3)) || !TrouverPrefab("PickUp4x4")
                || !TrouverPrefab("Remorque") || !TrouverPrefab(PrefabBoucher) || !TrouverPrefab(PrefabAbattoir) || !TrouverPrefab(PrefabEnclosVente))
            {
                Debug.LogError("Vente des bêtes : il manque un prefab (Vache, Taureau, TerrainNiveau3, PickUp4x4, Remorque, PnjBoucher, PnjAbattoir ou EnclosVente).");
                return false;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var vachePrefab = TrouverPrefab("Vache");
            var taureauPrefab = TrouverPrefab("Taureau");
            var paturagePrefab = TrouverPrefab(NomPrefabTerrain(3));
            var pickUpPrefab = TrouverPrefab("PickUp4x4");
            var remorquePrefab = TrouverPrefab("Remorque");
            var enclosPrefab = TrouverPrefab(PrefabEnclosVente);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);   // le sol des essais : 100 × 100 m, murs à 48 m

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            // John entre le pâturage (sud) et le pick-up, tourné vers ses bêtes
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -9f), out _, out var mains, out var interaction);
            mains.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            // ───── la rue, au nord ─────
            var gris = MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f));
            var trottoir = MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f));
            Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(0f, 0.01f, 12f), new Vector3(90f, 0.02f, 8f), gris, false);
            Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(0f, 0.06f, 30f), new Vector3(60f, 0.12f, 6f), trottoir);

            // ───── ton pâturage, au sud ─────
            var terrain = (GameObject)PrefabUtility.InstantiatePrefab(paturagePrefab, scene);
            terrain.name = "Ton pâturage";
            terrain.transform.SetPositionAndRotation(new Vector3(0f, 0f, -30f), Quaternion.Euler(0f, 180f, 0f));
            var paturage = terrain.GetComponent<Paturage>();

            // ───── ton pick-up et la remorque derrière lui, pas accrochée ─────
            var pickUp = (GameObject)PrefabUtility.InstantiatePrefab(pickUpPrefab, scene);
            pickUp.name = "Ton pick-up";
            pickUp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var boitePickUp = BoiteVitrine(pickUp);
            var remorque = (GameObject)PrefabUtility.InstantiatePrefab(remorquePrefab, scene);
            remorque.name = "Remorque à bétail";
            var boiteRemorque = BoiteVitrine(remorque);
            // l'avant du timon 0,3 m derrière le pare-chocs ([E] sur elle l'accroche : distanceAccroche 4 m)
            remorque.transform.position = new Vector3(0f, 0f, boitePickUp.min.z - boiteRemorque.max.z + remorque.transform.position.z - 0.3f);
            Vector3 placePickUp = new Vector3(9f, 0.05f, -4f);
            remorque.transform.position += placePickUp;
            pickUp.transform.position = placePickUp;

            // ───── le boucher (ouest) et l'abattoir (est), chacun son enclos de vente devant lui ─────
            var boucher = ConstruireBoucher(m, reglages, new Vector3(-14f, 0.12f, 31f), new Vector3(-14f, 0.12f, 0f));
            var abattoir = ConstruireAcheteur(m, reglages, remorque.GetComponent<Remorque>(), null, new Vector3(14f, 0.12f, 31f), new Vector3(14f, 0.12f, 0f));
            Lier(boucher, "remorque", remorque.GetComponent<Remorque>());
            foreach (var x in new[] { -14f, 14f })
            {
                var enclos = (GameObject)PrefabUtility.InstantiatePrefab(enclosPrefab, scene);
                enclos.name = x < 0f ? "Enclos de vente du boucher" : "Enclos de vente de l'abattoir";
                // l'entrée (côté -Z du prefab) face à la rue
                enclos.transform.SetPositionAndRotation(new Vector3(x, 0f, 22f), Quaternion.identity);
            }

            // ───── l'essai ─────
            var essai = new GameObject("Essai de la vente des bêtes").AddComponent<EssaiVenteBetes>();
            Lier(essai, "paturage", paturage);
            Lier(essai, "modeleVache", vachePrefab.GetComponent<Bovin>());
            Lier(essai, "modeleTaureau", taureauPrefab.GetComponent<Bovin>());
            Lier(essai, "boucher", boucher);
            Lier(essai, "abattoir", abattoir ? abattoir.GetComponent<Abattoir>() : null);
            var so = new SerializedObject(essai);
            var liste = so.FindProperty("betes");
            var lignes = new (string nom, Bovin.Sexe sexe, EssaiVenteBetes.Preparation prep)[]
            {
                ("Taureau 1", Bovin.Sexe.Taureau, EssaiVenteBetes.Preparation.Excellent),
                ("Taureau 2", Bovin.Sexe.Taureau, EssaiVenteBetes.Preparation.Superieur),
                ("Taureau 3", Bovin.Sexe.Taureau, EssaiVenteBetes.Preparation.PasPrete),
                ("Vache 1", Bovin.Sexe.Vache, EssaiVenteBetes.Preparation.Excellent),
                ("Vache 2", Bovin.Sexe.Vache, EssaiVenteBetes.Preparation.Superieur),
                ("Vache 3", Bovin.Sexe.Vache, EssaiVenteBetes.Preparation.PasPrete),
            };
            liste.arraySize = lignes.Length;
            for (int i = 0; i < lignes.Length; i++)
            {
                var e = liste.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("nom").stringValue = lignes[i].nom;
                e.FindPropertyRelative("sexe").enumValueIndex = (int)lignes[i].sexe;
                e.FindPropertyRelative("preparation").enumValueIndex = (int)lignes[i].prep;
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            // le sol partout où l'on marche, pose ou conduit (scene-essai-sol-verifie)
            Physics.SyncTransforms();
            foreach (var p in new[] { new Vector3(0f, 0f, -9f), placePickUp, remorque.transform.position, new Vector3(0f, 0f, -30f),
                         new Vector3(-14f, 0f, 22f), new Vector3(14f, 0f, 22f), new Vector3(-14f, 0f, 31f), new Vector3(14f, 0f, 31f), new Vector3(0f, 0f, 12f) })
                if (!Physics.Raycast(p + Vector3.up * 5f, Vector3.down, 20f))
                    Debug.LogWarning($"Vente des bêtes : pas de sol en {p} !");
            var bornes = new Bounds(terrain.transform.position, Vector3.zero);
            foreach (var r in terrain.GetComponentsInChildren<Renderer>()) bornes.Encapsulate(r.bounds);
            if (Mathf.Abs(bornes.min.z) > 46f || Mathf.Abs(bornes.max.x) > 46f || Mathf.Abs(bornes.min.x) > 46f)
                Debug.LogWarning($"Vente des bêtes : le pâturage dépasse le sol des essais ({bornes.min} → {bornes.max}).");

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiVenteBetes));
            EditorSceneManager.SaveScene(scene, CheminEssaiVenteBetes);
            Selection.activeGameObject = essai.gameObject;
            Debug.Log($"Scène de la vente des bêtes : {CheminEssaiVenteBetes} (pâturage {bornes.min.x:0}..{bornes.max.x:0} × {bornes.min.z:0}..{bornes.max.z:0}).");
            return true;
        }
    }
}

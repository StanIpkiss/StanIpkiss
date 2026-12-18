using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI DU MARCHÉ DE LA VIANDE DES HILL (2026-12-02, Benjamin : « fais le prototype, carte blanche ; il faut que j'arrive à
    // sentir le gameplay » ; Docs/MarcheViande.md). Assets/Ranch/Scenes/Essais/MarcheViande.unity (générée : rien de Benjamin dedans), sur
    // le sol des essais (100 × 100 m) :
    //  - une rue ; à l'ouest LA BOUCHERIE DES HILL (tenue par le clan : leurs clients, leur boucher qui t'achète tes bêtes, leur étal, leur
    //    pancarte « FERMÉ », leurs hommes devant) ; à l'est TA BOUCHERIE (ton employé, ton étal où tu mènes une bête, le racket des Hill) ;
    //  - au sud, ton pâturage et 8 vaches prêtes pour le boucher ; John entre les deux, 2 000 $ en poche ;
    //  - MarcheViande : le marché (réglages sur l'objet « Marché de la viande »).
    // « TOUT LANCER : le marché de la viande des Hill » : la scène (faite une fois, puis rouverte), les clients, Play. [F8] > Viande : l'état en
    // clair ; journal Logs/Tests/marche_viande.txt.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiMarcheViande = "Assets/Ranch/Scenes/Essais/MarcheViande.unity";

        [OutilRanch("Ranch/Essais/TOUT LANCER : le marché de la viande des Hill")]
        static void ToutLancerMarcheViande()
        {
            if (ApresLePlay(ToutLancerMarcheViande)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiMarcheViande)) EditorSceneManager.OpenScene(CheminEssaiMarcheViande);
            // (une scène d'avant la 2e version, sans le commerçant des Hill : refaite ; générée, rien de Benjamin dedans)
            if ((!File.Exists(CheminEssaiMarcheViande) || !Object.FindAnyObjectByType<MarcheViande>() || !GameObject.Find("Commerçant des Hill"))
                && !ConstruireEssaiMarcheViande()) return;
            PreparerClients(ChargerOuCreerReglages());
            var marche = Object.FindAnyObjectByType<MarcheViande>();
            if (marche) Selection.activeGameObject = marche.gameObject;
            Debug.Log("Ranch : marché de la viande : Play. Vends tes vaches au boucher des Hill (à l'ouest) ou mène-les à l'étal de ta boucherie (à l'est) ; " +
                      "[F8] > Viande pour l'état en clair et la vitesse du temps ; journal Logs/Tests/marche_viande.txt.");
            EditorApplication.EnterPlaymode();
        }

        [OutilRanch("Ranch/Essais/Refaire la scène du marché de la viande")]
        static void RefaireEssaiMarcheViande()
        {
            if (ApresLePlay(RefaireEssaiMarcheViande)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            ConstruireEssaiMarcheViande();
        }

        static bool ConstruireEssaiMarcheViande()
        {
            var vachePrefab = TrouverPrefab("Vache");
            var paturagePrefab = TrouverPrefab(NomPrefabTerrain(3));
            var boucherPrefab = TrouverPrefab("PnjBoucher");
            if (!vachePrefab || !paturagePrefab || !boucherPrefab)
            {
                Debug.LogError("Marché de la viande : il manque un prefab (Vache, TerrainNiveau3 ou PnjBoucher).");
                return false;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie);   // le sol des essais : 100 × 100 m, murs à 48 m

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            ConstruireJoueur(m, reglages, new Vector3(0f, 0.05f, -12f), out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            var gris = MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f));
            var trottoir = MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f));
            Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(0f, 0.01f, -6f), new Vector3(90f, 0.02f, 8f), gris, false);
            Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(0f, 0.06f, 0.5f), new Vector3(90f, 0.12f, 5f), trottoir);

            // ───── la boucherie des Hill (à l'ouest) : tenue par le clan, pas à vendre ─────
            var hill = ConstruireLocal(m, new Vector3(-9f, 0f, 3f), "Boucherie des Hill", 5000, false, out var commerceHill, out _);
            commerceHill.tenuParLeClan = true;
            commerceHill.clanDuQuartier = Clan.Hill;
            commerceHill.recetteParSemaine = 0;
            // ni pancarte « À VENDRE », ni caisse ni PC à toi
            var pancarte = hill.Find("Pancarte À VENDRE");
            if (pancarte) Object.DestroyImmediate(pancarte.gameObject);
            foreach (var c in hill.GetComponentsInChildren<CaisseCommerce>(true)) Object.DestroyImmediate(c);
            foreach (var pc in hill.GetComponentsInChildren<PCBoutique>(true)) Object.DestroyImmediate(pc.gameObject);
            // leurs clients viennent de l'ouest (ceux de ta boucherie, de l'est : ils ne se croisent pas)
            var arriveeHill = hill.Find("Arrivée des candidats");
            if (arriveeHill) arriveeHill.position = new Vector3(-40f, 0.12f, 1.6f);
            // (2e version, 2026-12-02, Benjamin : « la vente ne fonctionne pas » : il avait parlé à son employé et aux hommes des Hill, jamais au
            // boucher, caché au fond de la boutique) : LEUR BOUCHER est DEHORS, derrière leur étal, sur le trottoir, face à la rue : il t'achète
            // tes bêtes (son menu, ses paliers) au prix du marché ; leur commerçant, Earl Hill, sert leurs clients au comptoir
            var etalHill = Etal(m, hill, 3.1f, out var fermeHill);
            var boucherObjet = (GameObject)PrefabUtility.InstantiatePrefab(boucherPrefab, scene);
            boucherObjet.name = "Boucher des Hill";
            boucherObjet.transform.SetPositionAndRotation(etalHill.position + new Vector3(0f, 0f, 0.85f), Quaternion.LookRotation(Vector3.back));
            var boucher = boucherObjet.GetComponent<Acheteur>();
            if (boucher) Lier(boucher, "reglages", reglages);
            var poste = hill.Find("Poste du commerçant");
            var prefabEarl = PnjEssai("EarlHill", "Earl Hill", new[] { ("Boucherie des Hill. Qu'est-ce que je vous sers ?", new[] { "Rien, merci.", "…" }), ("Encore vous ?", new[] { "Je regarde.", "…" }) });
            if (prefabEarl && poste)
            {
                var earl = (GameObject)PrefabUtility.InstantiatePrefab(prefabEarl, scene);
                earl.name = "Commerçant des Hill";
                earl.transform.SetPositionAndRotation(poste.position, poste.rotation);
            }

            // ───── ta boucherie (à l'est) : à toi, ton employé, le racket des Hill ─────
            var commerceJoueur = BoutiqueDuRacket(scene, m, new Vector3(9f, 0f, 3f), "Ta boucherie", Clan.Hill, 500, ("JoeHale", "Joe Hale"),
                new[] { ("CarlVance", "Carl Vance"), ("WesTurner", "Wes Turner"), ("RoyMercer", "Roy Mercer") }, "PickUp4x4");
            var racineJoueur = commerceJoueur.transform;
            var arriveeJoueur = racineJoueur.Find("Arrivée des candidats");
            if (arriveeJoueur) arriveeJoueur.position = new Vector3(40f, 0.12f, 1.6f);
            var etalJoueur = Etal(m, racineJoueur, -3.1f, out var fermeJoueur);
            etalJoueur.gameObject.AddComponent<EtalViande>();

            // ───── les hommes des Hill devant leur boucherie (autant que leur force) ─────
            var prefabsHommes = new[]
            {
                PnjEssai("DaleHill", "Dale Hill", new[] { ("C'est la boucherie des Hill. Achète ou circule.", new[] { "D'accord.", "…" }), ("Encore toi ?", new[] { "Je passais.", "…" }) }),
                PnjEssai("BuckHill", "Buck Hill", new[] { ("Les Hill tiennent cette rue.", new[] { "Je vois.", "…" }), ("Quoi ?", new[] { "Rien.", "…" }) }),
                PnjEssai("RustyHill", "Rusty Hill", new[] { ("Tu vends ta viande ici ou nulle part.", new[] { "On verra.", "…" }), ("Tu cherches quelque chose ?", new[] { "Non.", "…" }) }),
            };
            var places = new[]
            {
                Vide("Place homme des Hill 1", hill, new Vector3(-3.9f, 0.12f, -3.6f)),
                Vide("Place homme des Hill 2", hill, new Vector3(-2.6f, 0.12f, -4.1f)),
                Vide("Place homme des Hill 3", hill, new Vector3(4.6f, 0.12f, -3.4f)),
            };
            foreach (var p in places) p.localRotation = Quaternion.LookRotation(Vector3.back);

            // ───── ton pâturage au sud, et 8 vaches prêtes pour le boucher ─────
            var terrain = (GameObject)PrefabUtility.InstantiatePrefab(paturagePrefab, scene);
            terrain.transform.SetPositionAndRotation(new Vector3(0f, 0f, -32f), Quaternion.Euler(0f, 180f, 0f));
            var paturage = terrain.GetComponent<Paturage>();
            var troupeau = new System.Collections.Generic.List<Bovin>();
            for (int i = 0; i < 8; i++)
            {
                var vache = (GameObject)PrefabUtility.InstantiatePrefab(vachePrefab, scene);
                vache.transform.SetPositionAndRotation(terrain.transform.TransformPoint(new Vector3(-7.5f + (i % 4) * 5f, 0f, i < 4 ? 1f : 5f)), Quaternion.Euler(0f, 47f * i, 0f));
                var bovin = vache.GetComponent<Bovin>();
                if (!bovin) continue;
                if (paturage) Lier(bovin, "paturage", paturage);
                troupeau.Add(bovin);
            }

            // ───── le marché ─────
            var marche = new GameObject("Marché de la viande").AddComponent<MarcheViande>();
            Lier(marche, "boucherieHill", commerceHill);
            if (boucher) Lier(marche, "boucherHill", boucher);
            Lier(marche, "boucherieJoueur", commerceJoueur);
            Lier(marche, "etalHill", etalHill);
            Lier(marche, "etalJoueur", etalJoueur);
            Lier(marche, "fermeHill", fermeHill);
            Lier(marche, "fermeJoueur", fermeJoueur);
            Lier(marche, "modeleBete", vachePrefab.GetComponent<Bovin>());
            Lier(marche, "pointNouvelleBete", terrain.transform);
            var so = new SerializedObject(marche);
            var champHommes = so.FindProperty("hommesHill");
            champHommes.arraySize = prefabsHommes.Length;
            for (int i = 0; i < prefabsHommes.Length; i++) champHommes.GetArrayElementAtIndex(i).objectReferenceValue = prefabsHommes[i];
            var champPlaces = so.FindProperty("placesHommes");
            champPlaces.arraySize = places.Length;
            for (int i = 0; i < places.Length; i++) champPlaces.GetArrayElementAtIndex(i).objectReferenceValue = places[i];
            var champTroupeau = so.FindProperty("troupeau");
            champTroupeau.arraySize = troupeau.Count;
            for (int i = 0; i < troupeau.Count; i++) champTroupeau.GetArrayElementAtIndex(i).objectReferenceValue = troupeau[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            // le sol partout où l'on marche (scene-essai-sol-verifie)
            foreach (var p in new[] { new Vector3(0f, 0f, -12f), new Vector3(-9f, 0f, 1f), new Vector3(9f, 0f, 1f), new Vector3(0f, 0f, -32f), new Vector3(-40f, 0f, 1.6f), new Vector3(40f, 0f, 1.6f) })
                if (!Physics.Raycast(p + Vector3.up * 5f, Vector3.down, 20f))
                    Debug.LogWarning($"Marché de la viande : pas de sol en {p} !");

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiMarcheViande));
            EditorSceneManager.SaveScene(scene, CheminEssaiMarcheViande);
            Selection.activeGameObject = marche.gameObject;
            Debug.Log($"Scène du marché de la viande : {CheminEssaiMarcheViande}.");
            return true;
        }

        // L'étal d'une boucherie, devant sa façade (côté rue, à « x » m de la porte) : une table et 10 morceaux de viande (le stock) ; et la
        // pancarte « FERMÉ » au-dessus de la porte (cachée ; le marché la montre quand il n'y a plus de viande).
        static Transform Etal(Materiaux m, Transform racine, float x, out GameObject ferme)
        {
            var etal = new GameObject("Étal").transform;
            etal.SetParent(racine, false);
            // (à 1,6 m de la façade : la place d'un vendeur derrière)
            etal.localPosition = new Vector3(x, 0.12f, -1.6f);
            Bloc(PrimitiveType.Cube, "Table", etal, new Vector3(0f, 0.45f, 0f), new Vector3(2.4f, 0.9f, 0.8f), m.boisSombre);
            var viande = MateriauExistant("ViandeEtal", new Color(0.62f, 0.16f, 0.14f));
            for (int i = 0; i < 10; i++)
                Bloc(PrimitiveType.Cube, $"Morceau {i + 1}", etal, new Vector3(-0.9f + (i % 5) * 0.45f, 0.99f, i < 5 ? -0.17f : 0.17f),
                    new Vector3(0.34f, 0.18f, 0.26f), viande, false);

            ferme = new GameObject("Pancarte FERMÉ");
            ferme.transform.SetParent(racine, false);
            ferme.transform.localPosition = new Vector3(0f, 2.95f, -0.22f);
            Bloc(PrimitiveType.Cube, "Panneau", ferme.transform, Vector3.zero, new Vector3(1.6f, 0.5f, 0.06f), MateriauExistant("PancarteFerme", new Color(0.55f, 0.1f, 0.08f)), false);
            var texte = new GameObject("FERMÉ").AddComponent<TextMeshPro>();
            texte.transform.SetParent(ferme.transform, false);
            texte.transform.localPosition = new Vector3(0f, 0f, -0.05f);
            texte.text = "FERMÉ";
            texte.font = StyleRanch.Titre ? StyleRanch.Titre : texte.font;
            texte.fontSize = 3f;
            texte.alignment = TextAlignmentOptions.Center;
            texte.color = new Color(0.98f, 0.94f, 0.85f);
            texte.rectTransform.sizeDelta = new Vector2(1.5f, 0.45f);
            ferme.SetActive(false);
            return etal;
        }
    }
}

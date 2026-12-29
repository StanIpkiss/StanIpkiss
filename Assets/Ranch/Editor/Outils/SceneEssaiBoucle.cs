using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    // LA BOUCLE COMPLÈTE (2026-12-28, Benjamin : « tu peux continuer dans la scène livraison protégée ; ajoute un pâturage, ajoute l'abattoir, le vrai, c'est-à-dire
    // qu'on peut déposer les bêtes ; et un commerçant aussi » ; Docs/LivraisonProtegee.md). Assets/Ranch/Scenes/Essais/BoucleLivraison.unity (générée : rien de
    // Benjamin dedans) : la carte de la livraison (SceneEssaiLivraison.cs), avec les VRAIS lieux de la scène de la négociation, repris tels quels :
    //  - au ranch : son pâturage de 8 places, les deux granges, la source, la fourche et le compost (ConstruirePaturageFumier), sa maison, son lit et son PC ;
    //  - en ville, dans la même rue : la boutique de Sam (ConstruireVitrine), puis le grand abattoir, son quai et son camion (ConstruireAbattoir).
    // Chaque lieu se construit autour de zéro (leurs places y sont écrites), puis il est décalé d'un bloc. Ce qui se passe : LivraisonBoucle.cs.
    //  - cinq salariés déjà embauchés, devant la maison, et trois autres à recruter à côté de la boutique de Sam (2026-12-28 : un salarié tué est perdu).
    // Pas de supermarché, pas de livraison des Hill chez Sam, pas de sauvegarde ([F5]).
    public static partial class ConstructeurScene
    {
        const string CheminEssaiBoucle = "Assets/Ranch/Scenes/Essais/BoucleLivraison.unity";
        const int VersionBoucle = 2;   // à monter quand la scène générée change (la carte de la livraison comprise)

        static readonly Rect SolBoucle = Rect.MinMaxRect(-370f, -330f, 490f, 305f);
        // (la rue des lieux est à z 12 : elle tombe sur la route du ranch, z −225, et sur celle de la ville, z 225)
        static readonly Vector3 PlaceDuRanch = new Vector3(-278f, 0f, -237f), PlaceDeLaVille = new Vector3(307f, 0f, 213f);
        static bool DansLeRanchBoucle(Vector3 p) => p.x < -236f && p.z < -192f;
        static bool DansLaVilleBoucle(Vector3 p) => p.x > 250f && p.z > 188f;

        class LieuxBoucle
        {
            public Transform paturage;
            public GameObject boucher;
            public EssaiNegociation essai;
            public Employe[] salaries;
        }

        [OutilRanch("Ranch/Essais/TOUT LANCER : la boucle complète (pâturage, Sam, abattoir)")]
        public static void ToutLancerBoucle()
        {
            // la première fois : un homme à côté de lui, une voiture devant, une derrière ; ensuite, ce qu'il a choisi dans la fenêtre
            const string dejaChoisi = "livraison_composee";
            if (PlayerPrefs.GetInt(dejaChoisi, 0) == 0) { Choisir(true, true, 2, true); PlayerPrefs.SetInt(dejaChoisi, 1); }
            else LivraisonProtegee.ArmeVoulue = true;
            LancerLivraison(true);
        }

        // Les prefabs qu'il faut, créés s'ils manquent, AVANT la nouvelle scène.
        static bool PreparerPrefabsBoucle()
        {
            if (!BoucherDeLaNegociation() || System.Array.Exists(ClientsDeLaBoutique(), c => !c) || System.Array.Exists(EmployesDeLAbattoir(), e => !e))
            {
                Debug.LogError("La boucle complète : Sam, ses clients ou les employés de l'abattoir n'ont pas pu être créés.");
                return false;
            }
            foreach (var nom in new[] { NomPrefabTerrain(2), "PickUp4x4", "Remorque", "Lasso" })
                if (!TrouverPrefab(nom)) { Debug.LogError($"La boucle complète : il manque le prefab {nom}."); return false; }
            return true;
        }

        // Un salarié (ou un candidat) de l'essai : le corps des PNJ, toujours la même tête. Au Play, RecrutementPnj lui donne le dialogue du recrutement.
        static Employe SalarieDeLaBoucle(ReglagesRanch reglages, Scene scene, string nom, int graine, Vector3 position, Vector3 face)
        {
            var o = new GameObject(nom);
            SceneManager.MoveGameObjectToScene(o, scene);
            o.transform.SetPositionAndRotation(position, Quaternion.LookRotation(face));
            var capsule = o.AddComponent<CapsuleCollider>();
            capsule.radius = 0.35f;
            capsule.height = 1.8f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            var corps = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(CheminCorpsPnj), o.transform);
            corps.name = "Apparence";
            corps.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            Regler(corps.GetComponentInChildren<ApparencePnj>(true), "graine", p => p.intValue = graine);
            var employe = o.AddComponent<Employe>();
            Lier(employe, "reglages", reglages);
            Regler(employe, "nom", p => p.stringValue = nom);
            return employe;
        }

        // Ce que « construire » ajoute à la scène, déplacé d'un bloc.
        static void ConstruireAilleurs(Scene scene, Vector3 la, System.Action construire)
        {
            var avant = new System.Collections.Generic.HashSet<GameObject>(scene.GetRootGameObjects());
            construire();
            foreach (var o in scene.GetRootGameObjects()) if (!avant.Contains(o)) o.transform.position += la;
            Physics.SyncTransforms();
        }

        static LieuxBoucle ConstruireLieuxBoucle(Materiaux m, ReglagesRanch reglages, Scene scene)
        {
            var lieux = new LieuxBoucle { essai = new GameObject("Essai de la négociation").AddComponent<EssaiNegociation>() };

            // ───── le ranch ─────
            ConstruireAilleurs(scene, PlaceDuRanch, () =>
            {
                lieux.paturage = ConstruirePaturageFumier(m, reglages, scene);
                // (il a déjà son pick-up et sa remorque de la livraison)
                foreach (var o in scene.GetRootGameObjects()) if (o.name == "Pick-up" || o.name == "Van à bêtes") Object.DestroyImmediate(o);
                var fumier = Object.FindAnyObjectByType<EssaiFumier>();
                Regler(fumier, "depart", p => p.vector3Value += PlaceDuRanch);
            });

            ConstruireVilleBoucle(m, reglages, scene, lieux);
            return lieux;
        }

        // La ville (celle du ranch qui grandit aussi : SceneEssaiRanchQuiGrandit.cs).
        static void ConstruireVilleBoucle(Materiaux m, ReglagesRanch reglages, Scene scene, LieuxBoucle lieux) =>
            ConstruireAilleurs(scene, PlaceDeLaVille, () =>
            {
                Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(54f, 0.01f, 12f), new Vector3(182f, 0.02f, 8f), MateriauExistant("RouteEssai", new Color(0.27f, 0.26f, 0.26f)), false);
                Bloc(PrimitiveType.Cube, "Trottoir", null, new Vector3(-2f, 0.06f, 18.5f), new Vector3(14f, 0.12f, 5f), MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f)));
                var boutique = ConstruireLocalBoucherie(m, new Vector3(0f, 0f, 21f), out _, out var poste);
                var boucher = lieux.boucher = (GameObject)PrefabUtility.InstantiatePrefab(BoucherDeLaNegociation(), scene);
                boucher.name = "Boucher (Sam Miller)";
                boucher.transform.SetPositionAndRotation(poste.position, poste.rotation);
                PoserPancarteHoraires(m, boutique, boucher);
                // (il te connaît déjà : pas de premier service à lui rendre, on négocie tout de suite)
                foreach (var probleme in boucher.GetComponents<ProblemeCommercant>()) Object.DestroyImmediate(probleme);
                boucher.AddComponent<CommandesCommercant>();
                var vitrine = ConstruireVitrine(m, boutique, boucher.GetComponent<NegociationCommercant>());
                ConstruireAbattoir(m, reglages, scene, lieux.essai, vitrine, null);
            });

        // Sam, son essai (argent, heure), les bêtes, le pick-up et la remorque de John.
        static void BrancherLeCommercant(LieuxBoucle lieux, GameObject pickUp, GameObject remorque)
        {
            var essai = lieux.essai;
            var commercant = lieux.boucher.GetComponent<NegociationCommercant>();
            essai.version = VersionNegociation;
            Lier(essai, "commercant", commercant);
            Regler(essai, "commercants", p => { p.arraySize = 1; p.GetArrayElementAtIndex(0).objectReferenceValue = commercant; });
            Regler(essai, "devantures", p => { p.arraySize = 1; p.GetArrayElementAtIndex(0).vector3Value = PlaceDeLaVille + new Vector3(0f, 0.2f, 17.5f); });
            Regler(essai, "niveauDepart", p => p.intValue = 1);
            Lier(essai, "modeleVache", TrouverPrefab("Vache").GetComponent<Bovin>());
            Lier(essai, "modeleTaureau", TrouverPrefab("Taureau").GetComponent<Bovin>());
            Lier(essai, "pickUp", pickUp.GetComponent<Vehicule>());
            Regler(essai, "remorques", p => { p.arraySize = 1; p.GetArrayElementAtIndex(0).objectReferenceValue = remorque.GetComponent<Remorque>(); });
            EditorUtility.SetDirty(essai);
        }

        // Quand John, l'interface, son pick-up et sa remorque sont là : sa maison, et l'essai (troupeau, argent, heure).
        static void FinirLaBoucle(LieuxBoucle lieux, ReglagesRanch reglages, Scene scene, Temps temps, Transform canvas, GameObject pickUp, GameObject remorque)
        {
            var m = CreerMateriaux();
            ConstruireAffichageHeure(temps);
            var zone = ConstruireZoneRanch(m, PlaceDuRanch + new Vector3(-5f, 0f, -20f), new Vector2(80f, 44f), false, "Zone de ton terrain");
            Regler(zone, "nom", p => p.stringValue = "Ton terrain");
            var prefabMaison = TrouverPrefab("MaisonDepart");
            if (prefabMaison)
            {
                // à gauche du pâturage, la façade vers la route
                var maison = (GameObject)PrefabUtility.InstantiatePrefab(prefabMaison, scene);
                maison.name = "Ta maison";
                maison.transform.SetPositionAndRotation(PlaceDuRanch, Quaternion.LookRotation(Vector3.forward));
                var boite = BoiteVitrine(maison);
                maison.transform.position += new Vector3(PlaceDuRanch.x - 14f - boite.max.x, 0f, PlaceDuRanch.z - 2f - boite.max.z);
                Physics.SyncTransforms();
                var pc = maison.GetComponentInChildren<PosteDeGestion>(true);
                if (pc)
                {
                    Lier(pc, "zone", zone);
                    Regler(pc, "limitesHauteur", p => p.vector2Value = new Vector2(20f, 110f));
                    ConstruireInventairePC(new Carte { canvas = canvas.root, poste = pc });
                }
                var lit = maison.GetComponentInChildren<Lit>(true);
                if (lit) BrancherLit(lit, temps, ConstruireMenuBilan(reglages));
                else Debug.LogWarning("La boucle complète : la maison n'a pas de lit.");
            }
            else Debug.LogWarning("La boucle complète : il manque le prefab MaisonDepart (pas de lit pour passer la nuit).");

            var noms = new[] { "Cole", "Wyatt", "Hank", "Jesse", "Travis" };
            lieux.salaries = new Employe[noms.Length];
            for (int i = 0; i < noms.Length; i++) lieux.salaries[i] = SalarieDeLaBoucle(reglages, scene, noms[i], 21 + i, PlaceDuRanch + new Vector3(-16f - i * 1.2f, 0f, 1.5f), Vector3.forward);
            var candidats = new[] { "Boone", "Clint", "Mason" };
            for (int i = 0; i < candidats.Length; i++) SalarieDeLaBoucle(reglages, scene, candidats[i], 26 + i, PlaceDeLaVille + new Vector3(-8.2f + i * 1.1f, 0.12f, 17f), Vector3.back);

            BrancherLeCommercant(lieux, pickUp, remorque);
            Lier(lieux.essai, "paturage", lieux.paturage.GetComponent<Paturage>());

            // du sol partout où l'on marche ou conduit, et la place libre devant le pâturage
            Physics.SyncTransforms();
            foreach (var p in new[] { lieux.paturage.position, lieux.boucher.transform.position, PlaceDuRanch + new Vector3(0f, 0f, 12f), PlaceDeLaVille + new Vector3(0f, 0f, 17.5f), PlaceDeLaVille + new Vector3(60f, 0f, 17.5f), PlaceDeLaVille + new Vector3(134f, 0f, 25f) })
                if (!Physics.Raycast(new Vector3(p.x, 3f, p.z), Vector3.down, 20f)) Debug.LogError($"La boucle complète : pas de sol en {p} !");
            foreach (var c in Physics.OverlapBox(PlaceDuRanch + new Vector3(0f, 1.3f, 6f), new Vector3(1.6f, 0.9f, 8f), Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                Debug.LogWarning($"La boucle complète : « {c.name} » est à la place du pick-up, devant le pâturage.");
        }
    }
}

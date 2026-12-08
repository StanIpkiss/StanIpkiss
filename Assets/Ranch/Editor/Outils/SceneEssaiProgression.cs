using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA SCÈNE D'ESSAI DE LA PROGRESSION (2026-12-07, Benjamin : « fais-moi une scène avec tout ce qu'il faut pour vendre, et j'aimerais
    // tester chaque palier ») : Assets/Ranch/Scenes/Essais/Progression.unity (générée : rien de Benjamin dedans), sur un sol de 160 × 160 m
    // (murs invisibles à 78 m), tous les acheteurs du jeu le long d'UNE rue (est-ouest, z 0, son réseau routier : SceneProgression) :
    //  - au nord, les clients des œufs, un bâtiment chacun avec son enseigne : l'épicerie, la boulangerie, le café, le Stockman Diner, la
    //    supérette, la pizzeria, le saloon, le Mint Bar, le motel, le fast-food, la coopérative ;
    //  - au sud, d'ouest en est : 4 maisons (le quartier résidentiel : Mme Parker, puis les habitants), le bureau du comté (CITY HALL,
    //    l'employée et ses permis), le Grand Hotel, puis les acheteurs de bêtes, chacun son enclos ouvert sur la rue : la boucherie Miller,
    //    l'abattoir, le ranch du fleuve, le ranch des Reed, le parc d'engraissement (leurs éleveurs arrivent avec leur commande) ;
    //  - au sud-ouest, derrière les maisons, TON RANCH : John, son pick-up et le van, 10 paniers d'œufs pleins.
    // Chaque lieu porte une DistanceSimulee : la distance au ranch qu'il compte (ses étoiles, son délai, son prix), comme sur une vraie carte.
    // Les commandes d'œufs, de bêtes et le bureau du comté sont posés dans la scène. Tout le reste : [F8] > Progression.
    public static partial class ConstructeurScene
    {
        const string CheminEssaiProgression = "Assets/Ranch/Scenes/Essais/Progression.unity";
        const float DemiSolProgression = 80f;

        // (le lieu cherché par le jeu, le nom sur l'enseigne, la distance au ranch qu'il compte : < 250 m 1★, < 500 m 2★, au-delà 3★)
        static readonly (string lieu, string enseigne, float metres)[] LieuxNord =
        {
            ("BatimentGeneralStore", "L'épicerie", 429f),
            ("BAKERY", "La boulangerie", 180f),
            ("CAFE", "Le café", 650f),
            ("BatimentDiner", "Le Stockman Diner", 300f),
            ("GROCERY", "La supérette", 220f),
            ("PIZZA", "La pizzeria", 380f),
            ("SALOON", "Le saloon", 560f),
            ("MINT BAR", "Le Mint Bar", 450f),
            ("Motel", "Le motel", 700f),
            ("FastFood", "Le fast-food", 320f),
            ("Cooperative", "La coopérative", 800f),
        };
        static readonly float[] DistancesMaisons = { 150f, 200f, 350f, 600f };   // la 1re : Mme Parker (la plus proche du ranch)

        [OutilRanch("Ranch/Essais/Refaire la scène de la progression")]
        static void RefaireEssaiProgression()
        {
            if (ApresLePlay(RefaireEssaiProgression)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            VanAJour();
            ConstruireEssaiProgression();
        }

        // La scène (faite la 1re fois, sinon rouverte) ; faux : impossible.
        public static bool OuvrirEssaiProgression()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;
            VanAJour();
            if (File.Exists(CheminEssaiProgression)) EditorSceneManager.OpenScene(CheminEssaiProgression);
            // refaite si elle manque ou date d'avant le dernier changement (SceneProgression.VersionActuelle)
            var faite = Object.FindAnyObjectByType<SceneProgression>();
            if (!File.Exists(CheminEssaiProgression) || !faite || faite.Version < SceneProgression.VersionActuelle) return ConstruireEssaiProgression();
            return true;
        }

        static bool ConstruireEssaiProgression()
        {
            foreach (var nom in new[] { "PickUp4x4", "Remorque", PrefabBoucher, PrefabAbattoir, PrefabEnclosVente, "Panier" })
                if (!TrouverPrefab(nom)) { Debug.LogError($"Progression : il manque le prefab « {nom} »."); return false; }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // chargés APRÈS NewScene (elle décharge les assets)
            var reglages = ChargerOuCreerReglages();
            var m = CreerMateriaux();
            ConstruireEnvironnement(m, m.prairie, false);
            // le sol : 160 × 160 m, murs invisibles au bord
            Bloc(PrimitiveType.Plane, "Sol", null, Vector3.zero, new Vector3(16f, 1f, 16f), m.prairie);
            var limites = new GameObject("Limites").transform;
            float demi = DemiSolProgression - 2f;
            MurInvisible(limites, new Vector3(0f, 2f, demi), new Vector3(2f * demi, 4f, 1f));
            MurInvisible(limites, new Vector3(0f, 2f, -demi), new Vector3(2f * demi, 4f, 1f));
            MurInvisible(limites, new Vector3(demi, 2f, 0f), new Vector3(1f, 4f, 2f * demi));
            MurInvisible(limites, new Vector3(-demi, 2f, 0f), new Vector3(1f, 4f, 2f * demi));

            var temps = new GameObject("Temps").AddComponent<Temps>();
            Lier(temps, "reglages", reglages);
            ConstruireJourNuit(reglages, temps);
            Vector3 departJohn = new Vector3(-56f, 0.05f, -30f);
            ConstruireJoueur(m, reglages, departJohn, out _, out var mains, out var interaction);
            var interfaceJeu = ConstruireInterface(reglages, out var canvas);
            ConstruireInventaireJoueur(m, reglages, canvas, mains, interfaceJeu);
            ConstruirePoseObjets(m, reglages, mains, interfaceJeu, interaction);
            Lier(interaction, "interfaceJeu", interfaceJeu);
            ConstruireAffichageHeure(temps);
            BrancherClicsInterface();

            // ───── les systèmes de la vente (sur la carte, posés tout seuls) ─────
            var systemes = new GameObject("La vente (commandes, bureau du comté)");
            systemes.AddComponent<CommandesOeufs>();
            systemes.AddComponent<CommandesBetes>();
            systemes.AddComponent<BureauDuComte>();
            var essai = new GameObject("Essai de la progression").AddComponent<SceneProgression>();
            var soVersion = new SerializedObject(essai);
            soVersion.FindProperty("version").intValue = SceneProgression.VersionActuelle;
            soVersion.ApplyModifiedPropertiesWithoutUndo();
            var enseignes = new List<(TextMeshPro, string)>();

            // ───── la rue (z 0) et ses trottoirs ─────
            var gris = MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f));
            var trottoir = MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f));
            Bloc(PrimitiveType.Cube, "Chaussée", null, new Vector3(0f, 0.01f, 0f), new Vector3(156f, 0.02f, 8f), gris, false);
            Bloc(PrimitiveType.Cube, "Trottoir nord", null, new Vector3(0f, 0.06f, 5f), new Vector3(156f, 0.12f, 2f), trottoir);
            Bloc(PrimitiveType.Cube, "Trottoir sud", null, new Vector3(0f, 0.06f, -5f), new Vector3(156f, 0.12f, 2f), trottoir);

            var murs = new[]
            {
                MateriauExistant("FacadeEssaiCreme", new Color(0.86f, 0.8f, 0.68f)),
                MateriauExistant("FacadeEssaiBrique", new Color(0.62f, 0.34f, 0.26f)),
                MateriauExistant("FacadeEssaiBleu", new Color(0.45f, 0.56f, 0.64f)),
                MateriauExistant("FacadeEssaiVert", new Color(0.5f, 0.6f, 0.44f)),
            };
            var toit = MateriauExistant("ToitEssai", new Color(0.3f, 0.27f, 0.25f));

            // ───── au nord : les clients des œufs ─────
            var nord = new GameObject("Clients des œufs (nord)").transform;
            for (int i = 0; i < LieuxNord.Length; i++)
            {
                var (lieu, enseigne, metres) = LieuxNord[i];
                float x = -65f + i * 13f;
                BatimentProgression(nord, lieu, new Vector3(x, 0f, 14f), false, new Vector3(10f, 5f + (i % 3), 12f), murs[i % murs.Length], toit, metres, enseigne, enseignes);
            }

            // ───── au sud : les maisons, le bureau du comté, le Grand Hotel ─────
            var quartier = new GameObject(QuartierResidentiel.NomGroupe).transform;
            for (int i = 0; i < DistancesMaisons.Length; i++)
            {
                // un lot : la maison au milieu, la façade vers la rue (+Z local), la porte en (−2, 0, 4) (QuartierResidentiel)
                var lot = new GameObject($"Lot {i + 1}").transform;
                lot.SetParent(quartier, false);
                lot.SetPositionAndRotation(new Vector3(-65f + i * 13f, 0f, -16f), Quaternion.identity);
                Bloc(PrimitiveType.Cube, "Maison", lot, new Vector3(0f, 2.2f, 0f), new Vector3(8f, 4.4f, 7f), murs[(i + 2) % murs.Length]);
                Bloc(PrimitiveType.Cube, "Toit", lot, new Vector3(0f, 4.6f, 0f), new Vector3(8.6f, 0.4f, 7.6f), toit);
                Bloc(PrimitiveType.Cube, "Porte", lot, new Vector3(-2f, 1f, 3.55f), new Vector3(1f, 2f, 0.1f), toit, false);
                lot.gameObject.AddComponent<DistanceSimulee>();
                DistanceProgression(lot.gameObject, DistancesMaisons[i]);
                enseignes.Add((EnseigneProgression(lot, new Vector3(0f, 5.4f, 3.7f)), i == 0 ? "Mme Parker" : "Les habitants"));
            }
            // (le nom du groupe ne doit contenir AUCUN lieu : « … Grand Hotel » le faisait prendre pour l'hôtel, 2026-12-07)
            var sud = new GameObject("Rangée sud").transform;
            BatimentProgression(sud, reglages && !string.IsNullOrEmpty(reglages.lieuBureauComte) ? reglages.lieuBureauComte : "CITY HALL",
                     new Vector3(-12f, 0f, -14f), true, new Vector3(11f, 7f, 12f), murs[0], toit, -1f, "Bureau du comté", enseignes);
            BatimentProgression(sud, "GRAND HOTEL", new Vector3(2f, 0f, -14f), true, new Vector3(10f, 9f, 12f), murs[1], toit, 520f, "Le Grand Hotel", enseignes);

            // ───── au sud-est : les acheteurs de bêtes, chacun son enclos ouvert sur la rue (z −20, l'entrée vers le nord) ─────
            var pickUpPrefab = TrouverPrefab("PickUp4x4");
            var remorquePrefab = TrouverPrefab("Remorque");
            var enclosPrefab = TrouverPrefab(PrefabEnclosVente);
            var betes = new GameObject("Acheteurs de bêtes (sud-est)").transform;
            var versLaRue = Quaternion.Euler(0f, 180f, 0f);   // l'entrée de l'enclos (son côté −Z) vers le nord
            foreach (float x in new[] { 14f, 27f })
            {
                var enclos = (GameObject)PrefabUtility.InstantiatePrefab(enclosPrefab, scene);
                enclos.name = x < 20f ? "Enclos de vente du boucher" : "Enclos de vente de l'abattoir";
                enclos.transform.SetParent(betes, true);
                enclos.transform.SetPositionAndRotation(new Vector3(x, 0f, -20f), versLaRue);
            }
            // ton pick-up et le van (avant les acheteurs : ils se branchent dessus)
            var pickUp = (GameObject)PrefabUtility.InstantiatePrefab(pickUpPrefab, scene);
            pickUp.name = "Ton pick-up";
            pickUp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var boitePickUp = BoiteVitrine(pickUp);
            var remorque = (GameObject)PrefabUtility.InstantiatePrefab(remorquePrefab, scene);
            remorque.name = "Van à bêtes";
            var boiteRemorque = BoiteVitrine(remorque);
            remorque.transform.position = new Vector3(0f, 0f, boitePickUp.min.z - boiteRemorque.max.z + remorque.transform.position.z - 0.3f);
            Vector3 placePickUp = new Vector3(-44f, 0.05f, -26f);
            remorque.transform.position += placePickUp;
            pickUp.transform.position = placePickUp;

            var boucher = ConstruireBoucher(m, reglages, new Vector3(17.5f, 0.12f, -14.5f), new Vector3(17.5f, 0f, 0f));
            boucher.transform.SetParent(betes, true);
            Lier(boucher, "remorque", remorque.GetComponent<Remorque>());
            boucher.gameObject.AddComponent<DistanceSimulee>();
            DistanceProgression(boucher.gameObject, 450f);
            var abattoir = ConstruireAcheteur(m, reglages, remorque.GetComponent<Remorque>(), null, new Vector3(30.5f, 0.12f, -14.5f), new Vector3(30.5f, 0f, 0f));
            abattoir.SetParent(betes, true);
            abattoir.gameObject.AddComponent<DistanceSimulee>();
            DistanceProgression(abattoir.gameObject, 600f);
            enseignes.Add((PanneauProgression(betes, new Vector3(14f, 0f, -26f)), "La boucherie Miller"));
            enseignes.Add((PanneauProgression(betes, new Vector3(27f, 0f, -26f)), "L'abattoir"));
            // les ranchs et le parc d'engraissement : leur lieu (un nom que le jeu cherche) derrière leur repère « Livraison des bêtes » (l'enclos s'y pose en jeu)
            foreach (var (x, lieu, enseigne, metres) in new[] { (40f, "Ranch du fleuve", "Le ranch du fleuve", 900f), (53f, "Clan des Reed", "Le ranch des Reed", 1200f),
                                                            (66f, "Parc d'engraissement", "Le parc d'engraissement", 700f) })
            {
                var repere = new GameObject("Livraison des bêtes").transform;
                repere.SetParent(betes, true);
                repere.SetPositionAndRotation(new Vector3(x, 0f, -20f), versLaRue);
                var maison = new GameObject(lieu).transform;
                maison.SetParent(betes, true);
                maison.position = new Vector3(x, 0f, -32f);
                Bloc(PrimitiveType.Cube, "Grange", maison, new Vector3(0f, 2.5f, -3f), new Vector3(9f, 5f, 6f), murs[1]);
                maison.gameObject.AddComponent<DistanceSimulee>();
                DistanceProgression(maison.gameObject, metres);
                enseignes.Add((EnseigneProgression(maison, new Vector3(0f, 5.8f, 0.05f)), enseigne));
            }

            // ───── ton ranch (sud-ouest) : la zone, les paniers ─────
            // (Mme Parker : la maison la plus proche du centre, le Lot 1 ; la zone avec son trait, sinon erreur au Play, 2026-12-07)
            var ranch = ConstruireZoneRanch(m, new Vector3(-64f, 0f, -52f), new Vector2(24f, 36f), false, "Zone de ton terrain").gameObject;
            var panierPrefab = TrouverPrefab("Panier");
            var paniers = new GameObject("Tes paniers d'œufs").transform;
            for (int i = 0; i < 10; i++)
            {
                var panier = (GameObject)PrefabUtility.InstantiatePrefab(panierPrefab, scene);
                panier.transform.SetParent(paniers, true);
                panier.transform.SetPositionAndRotation(new Vector3(-60f + (i % 5) * 0.8f, 0.05f, -27f + (i / 5) * 0.8f), Quaternion.identity);
                var p = panier.GetComponent<Panier>();
                if (!p) continue;
                var so = new SerializedObject(p);
                so.FindProperty("remplirPourTester").boolValue = true;
                so.FindProperty("oeufsTest").intValue = so.FindProperty("contenance").intValue;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // ───── les enseignes (le texte traduit au Play) ─────
            var soEssai = new SerializedObject(essai);
            var listeE = soEssai.FindProperty("enseignes");
            var listeN = soEssai.FindProperty("nomsEnseignes");
            listeE.arraySize = listeN.arraySize = enseignes.Count;
            for (int i = 0; i < enseignes.Count; i++)
            {
                listeE.GetArrayElementAtIndex(i).objectReferenceValue = enseignes[i].Item1;
                listeN.GetArrayElementAtIndex(i).stringValue = enseignes[i].Item2;
            }
            soEssai.ApplyModifiedPropertiesWithoutUndo();

            // le sol partout où l'on marche, pose ou conduit (scene-essai-sol-verifie)
            Physics.SyncTransforms();
            var verifier = new List<Vector3> { departJohn, placePickUp, remorque.transform.position, ranch.transform.position, new Vector3(-60f, 0f, -27f) };
            for (int i = 0; i < LieuxNord.Length; i++) verifier.Add(new Vector3(-65f + i * 13f, 0f, 4.8f));
            foreach (float x in new[] { -65f, -52f, -39f, -26f, -12f, 2f, 14f, 27f, 40f, 53f, 66f }) verifier.Add(new Vector3(x, 0f, -8f));
            foreach (float x in new[] { 14f, 27f, 40f, 53f, 66f }) verifier.Add(new Vector3(x, 0f, -20f));
            int sansSol = 0;
            foreach (var p in verifier)
                if (Mathf.Abs(p.x) > demi || Mathf.Abs(p.z) > demi || !Physics.Raycast(p + Vector3.up * 30f, Vector3.down, 60f))
                {
                    sansSol++;
                    Debug.LogWarning($"Progression : pas de sol (ou hors des murs) en {p} !");
                }

            Directory.CreateDirectory(Path.GetDirectoryName(CheminEssaiProgression));
            EditorSceneManager.SaveScene(scene, CheminEssaiProgression);
            Selection.activeGameObject = essai.gameObject;
            Debug.Log($"Scène de la progression : {CheminEssaiProgression} ({LieuxNord.Length} clients des œufs au nord, 4 maisons, bureau du comté, " +
                      $"Grand Hotel, 5 acheteurs de bêtes ; {verifier.Count} places vérifiées, {sansSol} sans sol).");
            return true;
        }

        static void DistanceProgression(GameObject objet, float metres)
        {
            var d = objet.GetComponent<DistanceSimulee>();
            if (!d) return;
            var so = new SerializedObject(d);
            so.FindProperty("metres").floatValue = metres;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Un bâtiment : son objet racine porte le nom que le jeu cherche (au centre du bâtiment ; rien d'autre dans la scène ne contient ce
        // nom), un bloc, un toit, une porte et son enseigne sur la façade côté rue (+Z local ; auSud : le bâtiment est au sud de la rue).
        // metres < 0 : pas de distance simulée (le bureau du comté n'est pas un client).
        static void BatimentProgression(Transform parent, string lieu, Vector3 centre, bool auSud, Vector3 taille, Material mur, Material toit, float metres,
                             string enseigne, List<(TextMeshPro, string)> enseignes)
        {
            var racine = new GameObject(lieu).transform;
            racine.SetParent(parent, false);
            racine.SetPositionAndRotation(centre, auSud ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f));   // +Z local : vers la rue
            Bloc(PrimitiveType.Cube, "Bâtiment", racine, new Vector3(0f, taille.y / 2f, 0f), taille, mur);
            Bloc(PrimitiveType.Cube, "Toit", racine, new Vector3(0f, taille.y + 0.2f, 0f), new Vector3(taille.x + 0.6f, 0.4f, taille.z + 0.6f), toit);
            Bloc(PrimitiveType.Cube, "Porte d'entrée", racine, new Vector3(0f, 1.1f, taille.z / 2f + 0.05f), new Vector3(1.6f, 2.2f, 0.1f), toit, false);
            if (metres >= 0f)
            {
                racine.gameObject.AddComponent<DistanceSimulee>();
                DistanceProgression(racine.gameObject, metres);
            }
            enseignes.Add((EnseigneProgression(racine, new Vector3(0f, Mathf.Min(taille.y - 0.8f, 4f), taille.z / 2f + 0.08f)), enseigne));
        }

        // Une enseigne sur une façade (dans le repère du bâtiment, sa façade vers +Z local) : lisible depuis la rue.
        static TextMeshPro EnseigneProgression(Transform parent, Vector3 local)
        {
            var objet = new GameObject("Enseigne");
            objet.transform.SetParent(parent, false);
            objet.transform.localPosition = local;
            objet.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);   // le texte se lit en regardant vers −Z local (depuis la rue)
            var texte = objet.AddComponent<TextMeshPro>();
            texte.text = "";
            texte.fontSize = 9f;
            texte.alignment = TextAlignmentOptions.Center;
            texte.textWrappingMode = TextWrappingModes.NoWrap;
            texte.color = new Color(0.98f, 0.95f, 0.88f);
            texte.outlineWidth = 0.2f;
            texte.outlineColor = new Color32(40, 28, 18, 255);
            texte.rectTransform.sizeDelta = new Vector2(10f, 2f);
            if (StyleRanch.Titre) texte.font = StyleRanch.Titre;
            return texte;
        }

        // Un panneau sur un poteau, face à la rue (nord), pour un acheteur sans bâtiment.
        static TextMeshPro PanneauProgression(Transform parent, Vector3 pied)
        {
            var bois = MateriauExistant("ToitEssai", new Color(0.3f, 0.27f, 0.25f));
            var poteau = new GameObject("Panneau").transform;
            poteau.SetParent(parent, false);
            poteau.position = pied;
            Bloc(PrimitiveType.Cube, "Poteau", poteau, new Vector3(0f, 1.6f, 0f), new Vector3(0.2f, 3.2f, 0.2f), bois);
            Bloc(PrimitiveType.Cube, "Planche", poteau, new Vector3(0f, 3.4f, 0f), new Vector3(6f, 1.2f, 0.1f), bois);
            return EnseigneProgression(poteau, new Vector3(0f, 3.4f, 0.08f));
        }
    }
}

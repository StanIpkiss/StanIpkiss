using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // CROISER DES BOVINS (prototype du 2026-12-30, Docs/Croisement.md) : Essais/Croisement.unity, une COPIE de la scène de la clôture (« travaille sur une copie
    // de la scène ») à laquelle s'ajoutent l'enclos des croisements, sa mangeoire, et l'abattoir. La scène d'origine et la carte principale ne changent pas.
    // Vue de haut (le nord en haut) :        l'abattoir et son enclos
    //                                 le pâturage     l'enclos des croisements
    //                                 la maison, l'eau
    public static partial class ConstructeurScene
    {
        const string CheminEssaiCroisement = "Assets/Ranch/Scenes/Essais/Croisement.unity";
        const string DossierRaces = "Assets/Ranch/Races";
        const int VersionCroisement = 4;   // à monter quand la scène générée change (4 : les trois grosses bottes et la fourche à côté de la mangeoire)

        [OutilRanch("Ranch/Essais/TOUT LANCER : préparer et croiser des bovins")]
        static void ToutLancerCroisement()
        {
            if (Application.isPlaying && EssaiCroisement.Instance) { FenetreCroisement.Ouvrir(); EssaiCroisement.Instance.AllerAuPaturage(); return; }
            if (ApresLePlay(ToutLancerCroisement)) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(CheminEssaiCroisement)) EditorSceneManager.OpenScene(CheminEssaiCroisement);
            var dedans = Object.FindAnyObjectByType<EssaiCroisement>();
            if ((!dedans || dedans.version != VersionCroisement) && !ConstruireEssaiCroisement()) return;
            ReglagesDuCroisement();   // (une règle changée depuis : les croisements d'avant se mettent à jour)
            FenetreCroisement.Ouvrir();
            EditorApplication.EnterPlaymode();
        }

        // Le bouton Play d'Unity dans une scène d'une version d'avant : elle se refait d'abord, puis le Play part.
        [InitializeOnLoadMethod]
        static void SurveillerLePlayDesCroisements() => EditorApplication.playModeStateChanged += etat =>
        {
            if (etat != PlayModeStateChange.ExitingEditMode) return;
            var dedans = Object.FindAnyObjectByType<EssaiCroisement>();
            if (!dedans) return;
            if (dedans.version == VersionCroisement) { ReglagesDuCroisement(); return; }
            EditorApplication.isPlaying = false;
            EditorApplication.delayCall += ToutLancerCroisement;
        };

        [OutilRanch("Ranch/Essais/Préparer et croiser, en direct")]
        static void OuvrirCroisementEnDirect() => FenetreCroisement.Ouvrir();

        // ───── Les races et les réglages : créés s'ils manquent, jamais retouchés (ses valeurs restent) ─────

        static ReglagesCroisement ReglagesDuCroisement()
        {
            CreerDossier(DossierRanch, "Races");
            string chemin = $"{DossierRaces}/Croisement.asset";
            var reglages = AssetDatabase.LoadAssetAtPath<ReglagesCroisement>(chemin);
            if (!reglages)
            {
                reglages = ScriptableObject.CreateInstance<ReglagesCroisement>();
                AssetDatabase.CreateAsset(reglages, chemin);
            }

            RaceBovin Race(string fichier, string nom, bool croisee, Color32 corps, Color32 tete, Color32 dessous, System.Action<RaceBovin> regler = null)
            {
                string la = $"{DossierRaces}/{fichier}.asset";
                var race = AssetDatabase.LoadAssetAtPath<RaceBovin>(la);
                if (!race)
                {
                    race = ScriptableObject.CreateInstance<RaceBovin>();
                    race.nom = nom;
                    race.croisee = croisee;
                    race.corps = corps;
                    race.tete = tete;
                    race.dessous = dessous;
                    regler?.Invoke(race);
                    AssetDatabase.CreateAsset(race, la);
                }
                if (!race.reglages) { race.reglages = reglages; EditorUtility.SetDirty(race); }
                return race;
            }
            var hereford = Race("Hereford", "Hereford", false, new Color32(142, 74, 42, 255), new Color32(240, 226, 204, 255), new Color32(236, 218, 194, 255));
            var angus = Race("Angus", "Angus", false, new Color32(38, 36, 38, 255), new Color32(38, 36, 38, 255), new Color32(32, 30, 32, 255));
            // Hereford + Angus : trois races, selon les deux nourritures mélangées dans la mangeoire. (Les deux derniers noms sont provisoires.)
            var noire = Race("BlackBaldy", "Black Baldy", true, new Color32(38, 36, 38, 255), new Color32(240, 232, 220, 255), new Color32(38, 36, 38, 255));
            var bleue = Race("BlueBaldy", "Blue Baldy", true, new Color32(104, 122, 142, 255), new Color32(240, 236, 230, 255), new Color32(196, 204, 212, 255));
            var doree = Race("GoldenBaldy", "Golden Baldy", true, new Color32(212, 164, 84, 255), new Color32(246, 236, 214, 255), new Color32(236, 206, 148, 255));
            // (la première fois, ou les réglages d'avant : une seule nourriture y suffisait, donc deux fois la même propriété)
            if (!System.Array.Exists(reglages.croisements, c => c.a == hereford && c.b == angus) || System.Array.Exists(reglages.croisements, c => c.melange == c.avec))
            {
                reglages.croisements = new[]
                {
                    new ReglagesCroisement.Croisement { a = hereford, b = angus, melange = ProprieteMelange.Rustique, avec = ProprieteMelange.Muscle, veau = bleue },
                    new ReglagesCroisement.Croisement { a = hereford, b = angus, melange = ProprieteMelange.Rustique, avec = ProprieteMelange.Gras, veau = noire },
                    new ReglagesCroisement.Croisement { a = hereford, b = angus, melange = ProprieteMelange.Muscle, avec = ProprieteMelange.Gras, veau = doree },
                };
                EditorUtility.SetDirty(reglages);
            }
            // chaque nourriture donne un trait, le veau a les deux de son mélange (la première fois seulement : après, les chiffres sont à Benjamin)
            if (System.Array.TrueForAll(reglages.ingredients, i => string.IsNullOrEmpty(i.trait)))
            {
                foreach (var i in reglages.ingredients) i.trait = i.muscle > 0 ? "Plus lourde" : i.gras > 0 ? "Viande plus chère" : "Mange moins";
                foreach (var c in reglages.croisements)
                {
                    bool Donne(ProprieteMelange p) => c.melange == p || c.avec == p;
                    bool lourde = Donne(ProprieteMelange.Muscle), grasse = Donne(ProprieteMelange.Gras), sobre = Donne(ProprieteMelange.Rustique);
                    c.veau.poidsAdulte = lourde ? 600f : 400f;
                    c.veau.taille = lourde ? 1.12f : 1f;
                    c.veau.prixKg = grasse ? 3f : 2f;
                    c.veau.appetit = sobre ? 0.5f : 1f;
                    c.veau.corpulence = grasse ? sobre ? 0.55f : 0.85f : sobre ? -0.2f : 0f;
                    EditorUtility.SetDirty(c.veau);
                }
                EditorUtility.SetDirty(reglages);
            }
            // chaque ingrédient a sa nourriture, celle que la fourche prend dans sa grosse botte
            Nourriture Fourrage(string fichier, TypeNourriture type)
            {
                string la = $"{DossierNourritures}/{fichier}.asset";
                var n = AssetDatabase.LoadAssetAtPath<Nourriture>(la);
                if (n) return n;
                n = ScriptableObject.CreateInstance<Nourriture>();
                n.type = type;
                AssetDatabase.CreateAsset(n, la);
                return n;
            }
            foreach (var i in reglages.ingredients)
            {
                if (i.nourriture) continue;
                i.nourriture = i.icone == IconeIngredient.Luzerne ? Fourrage("Luzerne", TypeNourriture.Luzerne) : i.icone == IconeIngredient.Trefle ? Fourrage("Trefle", TypeNourriture.Trefle)
                    : AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/FoinMoyen.asset");
                EditorUtility.SetDirty(reglages);
            }
            AssetDatabase.SaveAssets();
            return reglages;
        }

        // Un petit enclos fait comme les pâturages (clôture, barrière, eau), son devant du côté -Z.
        static Paturage PetitEnclos(Materiaux m, ReglagesRanch reglages, string nom, string nomAffiche, Vector3 centre, float angle, Vector2 taille, int places, float marge, Vector2 barriere, out Transform cloture)
        {
            var racine = new GameObject(nom);
            var t = racine.transform;
            float x = taille.x / 2f, z = taille.y / 2f;
            var sol = Bloc(PrimitiveType.Plane, "Herbe", t, new Vector3(0f, 0.02f, 0f), new Vector3(taille.x / 10f, 1f, taille.y / 10f), m.herbe, false);
            cloture = Vide("Cloture", t, Vector3.zero);
            Cote(cloture, new Vector3(-x, 0f, z), new Vector3(x, 0f, z), false, m);
            Cote(cloture, new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), false, m);
            Cote(cloture, new Vector3(x, 0f, -z), new Vector3(x, 0f, z), false, m);
            // le devant : la barrière va de barriere.x à barriere.y (les gonds)
            if (barriere.x > -x + 0.1f) Troncon(cloture, new Vector3(-x, 0f, -z), new Vector3(barriere.x, 0f, -z), m.cloture);
            if (barriere.y < x - 0.1f) Troncon(cloture, new Vector3(barriere.y, 0f, -z), new Vector3(x, 0f, -z), m.cloture);
            foreach (float bord in new[] { barriere.x, barriere.y })
                Bloc(PrimitiveType.Cube, "Barriere", cloture, new Vector3(bord, 1.1f, -z), new Vector3(0.25f, 2.2f, 0.25f), m.boisSombre);
            AjouterBarriereOuverture(cloture, new Vector3(barriere.y, 0f, -z), Vector3.right);

            // l'eau, au fond
            var abreuvoir = ConstruireAbreuvoir(m, reglages, Vector3.zero);
            abreuvoir.transform.SetParent(t, false);
            abreuvoir.transform.localPosition = new Vector3(0f, 0f, z - 0.65f);
            Regler(abreuvoir, "remplirAuDepart", p => p.boolValue = true);
            Regler(abreuvoir, "remplissageDepart", p => p.floatValue = 1f);

            var paturage = racine.AddComponent<Paturage>();
            Lier(paturage, "reglages", reglages);
            Lier(paturage, "abreuvoir", abreuvoir);
            Lier(paturage, "herbe", AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/Herbe.asset"));
            Lier(paturage, "porte", Vide("PorteTroupeau", t, new Vector3((barriere.x + barriere.y) / 2f, 0f, -z)));   // (tournée vers l'intérieur)
            Lier(paturage, "sol", sol.GetComponent<Renderer>());
            Regler(paturage, "nomAffiche", p => p.stringValue = nomAffiche);
            Regler(paturage, "taille", p => p.vector2Value = taille);
            Regler(paturage, "capacitePropre", p => p.intValue = places);
            Regler(paturage, "marge", p => p.floatValue = marge);
            t.SetPositionAndRotation(centre, Quaternion.Euler(0f, angle, 0f));
            return paturage;
        }

        // La mangeoire du mélange (prefab) : un bac en bois sur quatre pieds, large pour deux bêtes. La racine est le Ratelier où elles mangent (côté +Z), le bac
        // porte ce que le joueur vise (MangeoireMelange).
        static Transform ConstruireModeleMangeoireMelange(Materiaux m, ReglagesRanch reglages)
        {
            const float longueur = 2.4f, largeur = 0.62f, bas = 0.34f, haut = 0.72f, bois = 0.06f;
            var racine = new GameObject("MangeoireMelange");
            var t = racine.transform;
            var bac = Vide("Bac", t, Vector3.zero);
            foreach (float x in new[] { -longueur / 2f + 0.12f, longueur / 2f - 0.12f })
                foreach (float z in new[] { -largeur / 2f + 0.06f, largeur / 2f - 0.06f })
                    Bloc(PrimitiveType.Cube, "Pied", bac, new Vector3(x, bas / 2f, z), new Vector3(0.1f, bas, 0.1f), m.boisSombre, false);
            Bloc(PrimitiveType.Cube, "Fond", bac, new Vector3(0f, bas, 0f), new Vector3(longueur, bois, largeur), m.boisSombre, false);
            foreach (float cote in new[] { -1f, 1f })
            {
                Bloc(PrimitiveType.Cube, "Planche", bac, new Vector3(0f, (bas + haut) / 2f, cote * largeur / 2f), new Vector3(longueur, haut - bas, bois), m.boisRatelier, false);
                Bloc(PrimitiveType.Cube, "Bout", bac, new Vector3(cote * longueur / 2f, (bas + haut) / 2f, 0f), new Vector3(bois, haut - bas, largeur + bois), m.boisRatelier, false);
            }
            var corps = bac.gameObject.AddComponent<BoxCollider>();   // (tout le bac d'un bloc : on le vise n'importe où)
            corps.center = new Vector3(0f, haut / 2f, 0f);
            corps.size = new Vector3(longueur + bois, haut, largeur + bois);

            var niveau = Vide("Niveau", t, new Vector3(0f, bas + 0.2f, 0f));   // (vide : ce qu'on voit, ce sont les tas de MangeoireMelange)
            var brins = Particules("Brins", t, new Vector3(0f, haut, 0f), m.particules, new Color(0.9f, 0.8f, 0.4f, 1f),
                duree: new Vector2(0.4f, 0.8f), vitesse: new Vector2(0.5f, 1.5f), taille: new Vector2(0.03f, 0.06f),
                gravite: 0.6f, angleCone: 40f, rayonCone: 0.3f, debit: 0f);
            var ratelier = racine.AddComponent<Ratelier>();
            Lier(ratelier, "reglages", reglages);
            Lier(ratelier, "niveauFoin", niveau);
            Lier(ratelier, "brins", brins);
            Regler(ratelier, "longueur", p => p.floatValue = longueur);

            var mangeoire = bac.gameObject.AddComponent<MangeoireMelange>();
            Lier(mangeoire, "bac", ratelier);
            Lier(mangeoire, "nourriture", AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/FoinMoyen.asset"));
            Lier(mangeoire, "fond", Vide("Dans le bac", bac, new Vector3(0f, bas + bois / 2f, 0f)));
            return t;
        }

        static bool ConstruireEssaiCroisement()
        {
            foreach (var nom in new[] { "Vache", "Taureau", "Lasso" })
                if (!TrouverPrefab(nom)) { Debug.LogError($"Croisement : il manque le prefab {nom}."); return false; }
            if (!File.Exists(CheminEssaiCloture) && !ConstruireEssaiCloture()) return false;
            // (elle est peut-être ouverte, d'une version d'avant : on la quitte pour la remplacer)
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(CheminEssaiCroisement);
            if (!AssetDatabase.CopyAsset(CheminEssaiCloture, CheminEssaiCroisement)) { Debug.LogError("Croisement : la scène de la clôture n'a pas pu être copiée."); return false; }
            var scene = EditorSceneManager.OpenScene(CheminEssaiCroisement);
            var reglages = ChargerOuCreerReglages();
            // (CreerMateriaux change le mélange du plastique de la bonbonne, un matériau du vrai jeu : il retrouve sa valeur)
            var plastique = AssetDatabase.LoadAssetAtPath<Material>("Assets/Ranch/Genere/Materiaux/BonbonnePlastique.mat");
            float melange = plastique ? plastique.GetFloat("_SrcBlend") : 0f;
            var m = CreerMateriaux();
            if (plastique) plastique.SetFloat("_SrcBlend", melange);
            var croisement = ReglagesDuCroisement();

            // l'essai de la clôture s'en va, son pâturage reste
            var ancien = Object.FindAnyObjectByType<EssaiCloture>();
            var paturage = GameObject.Find("Le pâturage")?.GetComponent<Paturage>();
            if (!paturage) { Debug.LogError("Croisement : « Le pâturage » n'est pas dans la scène copiée."); return false; }
            if (ancien) Object.DestroyImmediate(ancien.gameObject);
            Regler(paturage, "capacitePropre", p => p.intValue = 16);
            foreach (var fumier in Object.FindObjectsByType<FumierPaturage>(FindObjectsInactive.Include, FindObjectsSortMode.None)) fumier.enabled = false;   // (hors de cet essai)

            // ───── l'enclos des croisements, à l'est du pâturage : devant, de gauche à droite, la mangeoire dans la clôture (on la remplit de dehors), puis la barrière ─────
            var centreEnclos = new Vector3(24f, 0f, 5f);
            Physics.SyncTransforms();
            foreach (var c in Physics.OverlapBox(centreEnclos + Vector3.up * 1.4f, new Vector3(6f, 0.9f, 5f)))
                Debug.LogWarning($"Croisement : « {c.name} » est dans l'enclos des croisements.", c);
            var enclosPaturage = PetitEnclos(m, reglages, "Enclos des croisements", "l'enclos des croisements", centreEnclos, 0f, new Vector2(12f, 10f), 6, 1.5f, new Vector2(-1f, 3f), out var cloture);
            const float xMangeoire = -3.5f, devant = -5f;
            OuvrirClotureDevant(cloture, devant, xMangeoire, 1.35f);
            var bac = InstancierPrefab("MangeoireMelange", () => ConstruireModeleMangeoireMelange(m, reglages), Vector3.zero, Quaternion.identity, DossierPaturages);
            bac.SetParent(enclosPaturage.transform, false);
            bac.localPosition = new Vector3(xMangeoire, 0f, devant + 0.05f);
            var mangeoire = bac.GetComponentInChildren<MangeoireMelange>();
            Lier(enclosPaturage, "ratelier", bac.GetComponent<Ratelier>());
            var enclos = enclosPaturage.gameObject.AddComponent<EnclosCroisement>();
            Lier(enclos, "paturage", enclosPaturage);
            Lier(enclos, "barriere", enclosPaturage.GetComponentInChildren<Barriere>());
            Lier(enclos, "mangeoire", mangeoire);
            Lier(enclos, "reglages", croisement);
            Lier(mangeoire, "enclos", enclos);

            // ───── les trois grosses bottes, à gauche de la mangeoire, dans l'ordre des réglages, et la fourche sur la plus proche ─────
            var bottes = new SupportFoin[croisement.ingredients.Length];
            for (int i = 0; i < bottes.Length; i++)
            {
                var support = (GameObject)PrefabUtility.InstantiatePrefab(PrefabSupportFoin(m), scene);
                support.name = $"Grosse botte : {croisement.ingredients[i].nom}";
                support.transform.position = centreEnclos + new Vector3(xMangeoire - 2.75f - 2.1f * (bottes.Length - 1 - i), 0f, devant - 0.87f);
                bottes[i] = support.GetComponent<SupportFoin>();
                Lier(bottes[i], "foin", croisement.ingredients[i].nourriture);
            }
            var fourche = (GameObject)PrefabUtility.InstantiatePrefab(PrefabFourcheAvecFoin(m), scene);
            fourche.name = "Fourche de la mangeoire";
            fourche.transform.SetPositionAndRotation(bottes[bottes.Length - 1].transform.TransformPoint(new Vector3(0.84f, 1.55f, -0.75f)), Quaternion.Euler(-90f, 0f, 0f));

            // ───── l'abattoir, au nord : le bâtiment, l'enclos, le quai et l'employé de la carte ─────
            float l = LocalAbattoir.x, p2 = LocalAbattoir.y;
            var facade = new Vector3(-20f, 0f, 26f);
            Bloc(PrimitiveType.Cube, "Trottoir", null, facade + new Vector3(0f, 0.06f, -2.5f), new Vector3(l + 4f, 0.12f, 5f), MateriauExistant("TrottoirEssai", new Color(0.62f, 0.6f, 0.56f)));
            var batiment = ConstruireLocalBoucherie(m, facade, out _, out _, "Abattoir", l, p2);
            PorteDeServiceAbattoir(batiment, l, p2);
            var vente = PoserEnclosVente("Enclos de l'abattoir", facade + new Vector3(l / 2f + 3f + EnclosAbattoir.x / 2f, 0f, 4f), EnclosAbattoir, 36);
            var quai = vente.GetComponentInChildren<QuaiLivraison>();
            var employe = (GameObject)PrefabUtility.InstantiatePrefab(EmployesDeLAbattoir()[0], scene);
            employe.name = "Employé de l'abattoir";
            employe.transform.SetPositionAndRotation(vente.TransformPoint(new Vector3(EnclosAbattoir.x / 2f + 0.9f, 0f, EnclosAbattoir.y / 2f - 0.5f)), Quaternion.LookRotation(quai.transform.forward));
            var prix = new GameObject("Abattoir (prix)");
            prix.transform.position = quai.transform.position + quai.transform.forward * 3f;
            var acheteur = prix.AddComponent<Abattoir>();
            Lier(acheteur, "reglages", reglages);
            var central = new GameObject("Grand abattoir").AddComponent<AbattoirCentral>();
            Lier(central, "enclos", vente.GetComponent<EnclosVente>());
            Lier(central, "batiment", batiment);
            Lier(central, "receptionniste", employe.transform);
            Lier(central, "acheteur", acheteur);

            // ───── l'essai ─────
            var essai = new GameObject("Essai des croisements").AddComponent<EssaiCroisement>();
            essai.version = VersionCroisement;
            Lier(essai, "reglages", croisement);
            Lier(essai, "paturage", paturage);
            Lier(essai, "enclos", enclos);
            Lier(essai, "abattoir", central);
            Lier(essai, "modeleVache", TrouverPrefab("Vache").GetComponent<Bovin>());
            Lier(essai, "modeleLasso", TrouverPrefab("Lasso").GetComponent<Lasso>());
            Regler(essai, "bottes", p =>
            {
                p.arraySize = bottes.Length;
                for (int i = 0; i < bottes.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = bottes[i];
            });
            var races = new[] { "Hereford", "Angus" };   // (une seule paire pour ce premier essai)
            Regler(essai, "racesAuDepart", p =>
            {
                p.arraySize = races.Length;
                for (int i = 0; i < races.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = AssetDatabase.LoadAssetAtPath<RaceBovin>($"{DossierRaces}/{races[i]}.asset");
            });
            var reperes = new GameObject("Où amener John").transform;
            void Repere(string champ, string nom, Vector3 position, Vector3 regard)
            {
                var r = Vide(nom, reperes, position);
                r.rotation = Quaternion.LookRotation(regard);
                Lier(essai, champ, r);
            }
            Vector3 entree = vente.position + new Vector3(0f, 0f, -EnclosAbattoir.y / 2f - 3f);
            Repere("devantPaturage", "Devant le pâturage", new Vector3(1.5f, 0f, -4.5f), Vector3.forward);
            Repere("devantEnclos", "Devant l'enclos des croisements", centreEnclos + new Vector3(xMangeoire - 1.9f, 0f, devant - 5.2f), Vector3.forward);
            Repere("devantAbattoir", "Devant l'abattoir", entree, Vector3.forward);

            Physics.SyncTransforms();
            foreach (var p in new[] { centreEnclos, centreEnclos + new Vector3(6f, 0f, 5f), centreEnclos + new Vector3(0f, 0f, -9f), facade, facade + new Vector3(0f, 0f, p2 + 5f), entree, quai.transform.position + quai.transform.forward * 20f })
                if (!Physics.Raycast(p + Vector3.up * 12f, Vector3.down, 30f)) Debug.LogWarning($"Croisement : pas de sol en {p} !");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, CheminEssaiCroisement);
            Debug.Log($"Scène des croisements : {CheminEssaiCroisement}.");
            return true;
        }
    }

    // CROISER EN DIRECT (méthode de debug) : pour Benjamin et Claude, jamais pour le joueur.
    public class FenetreCroisement : EditorWindow
    {
        Vector2 defil;

        public static void Ouvrir() => GetWindow<FenetreCroisement>("Croiser : en direct");

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            var e = EssaiCroisement.Instance;
            if (!Application.isPlaying || !e) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : préparer et croiser des bovins » : l'état s'affiche ici pendant le Play.", MessageType.Info); return; }
            defil = EditorGUILayout.BeginScrollView(defil);

            EditorGUILayout.LabelField($"Temps ×{e.Vitesse:0.#}  (touche {e.ToucheTemps} dans le jeu)", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            foreach (float v in e.Vitesses) if (GUILayout.Button($"×{v:0.#}", GUILayout.Height(24f))) e.ChangerVitesse(v);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("M'amener", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Pâturage", GUILayout.Height(24f))) e.AllerAuPaturage();
            if (GUILayout.Button("Enclos", GUILayout.Height(24f))) e.AllerALEnclos();
            if (GUILayout.Button("Abattoir", GUILayout.Height(24f))) e.AllerALAbattoir();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Des bêtes, tout de suite", EditorStyles.boldLabel);
            if (GUILayout.Button("Une vache Hereford et un taureau Angus, déjà dans l'enclos", GUILayout.Height(28f))) e.CoupleDansLEnclos();
            if (GUILayout.Button("Une naissance : une vache prête à mettre bas, John à côté", GUILayout.Height(28f))) e.UneNaissance();
            if (GUILayout.Button("Ajouter une vache et un taureau de chaque race au pâturage")) e.BetesDeDepart();

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("Enclos des croisements : " + e.Enclos.Etat, MessageType.None);
            float reste = e.Enclos.Mangeoire.PartRestante;
            EditorGUI.ProgressBar(EditorGUILayout.GetControlRect(false, 20f), reste, reste > 0f ? $"Mangeoire : encore {reste * 100f:0} %" : "Mangeoire vide");

            if (GUILayout.Button("Refaire le plein de foin, de luzerne et de trèfle")) e.FaireLePlein();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Les bêtes", EditorStyles.boldLabel);
            foreach (var b in Bovin.Toutes)
            {
                if (!b || !b.Race) continue;
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(e.EnClair(b), EditorStyles.wordWrappedMiniLabel);
                if (GUILayout.Button("Voir", GUILayout.Width(44f))) { Selection.activeGameObject = b.gameObject; if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected(); }
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space();
            if (GUILayout.Button("Ouvrir les réglages (ingrédients, croisements, durées)", GUILayout.Height(24f))) Selection.activeObject = e.Reglages;
            EditorGUILayout.LabelField("Dernier événement : " + e.Dernier, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.LabelField("Journal : Logs/Tests/croisement.txt", EditorStyles.miniLabel);
            EditorGUILayout.EndScrollView();
        }
    }
}

using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA BOUCLE COMPLÈTE, DANS UNE COPIE DE LA CARTE PRINCIPALE (2026-12-03, Benjamin : « une autre scène de la carte principale, pour
    // tester les mécaniques, une boucle complète : une petite scène où il n'y a rien, je ne vais pas m'immerger » ; Docs/BoucleClans.md).
    // Étape 1 (validée : « exactement, c'est ça ») :
    //  - « Créer la copie d'essai de la carte principale » : Scenes/Essais/CartePrincipaleBoucle.unity, copie de CartePrincipale (sa vraie
    //    partie n'est pas touchée) ;
    //  - LA MAIRIE et LE BUREAU DU SHÉRIF (Benjamin : « les bâtiments importants du jeu ; n'hésite pas à ce que ça prenne de la place ; pas
    //    dans la ville, juste à côté, sur les gros terrains du centre ») : deux grands prefabs (Prefabs/Ville/Mairie, BureauSherif), en
    //    blocs simples (les vrais modèles viendront), posés par Benjamin (« Poser … ici » : objet sélectionné ou centre de la vue Scene,
    //    la façade tournée vers la vue), dans la COPIE seulement. Un socle sous chacun (ils ne flottent pas sur une pente).
    public static partial class ConstructeurScene
    {
        // (CheminCartePrincipale : ConstructeurCartePrincipale.cs)
        const string CheminCarteBoucle = "Assets/Ranch/Scenes/Essais/CartePrincipaleBoucle.unity";
        const string NomSceneBoucle = "CartePrincipaleBoucle";
        const string PrefabMairie = "Mairie", PrefabBureauSherif = "BureauSherif";

        [OutilRanch("Ranch/Boucle/Créer la copie d'essai de la carte principale")]
        static void CreerCopieCarteBoucle()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError("Copie de la carte : sortir du mode Play d'abord."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (!File.Exists(CheminCartePrincipale)) { Debug.LogError($"Copie de la carte : {CheminCartePrincipale} introuvable."); return; }
            if (File.Exists(CheminCarteBoucle))
            {
                int choix = EditorUtility.DisplayDialogComplex("Copie d'essai de la carte",
                    "La copie d'essai existe déjà (avec ce que tu y as posé : mairie, bureau du shérif…).\n\n" +
                    "L'ouvrir telle quelle, ou la remplacer par une nouvelle copie de la carte principale (ce que tu y as posé sera perdu) ?",
                    "L'ouvrir", "Annuler", "La remplacer");
                if (choix == 1) return;
                if (choix == 0) { EditorSceneManager.OpenScene(CheminCarteBoucle); Debug.Log("Copie d'essai de la carte : ouverte."); return; }
                AssetDatabase.DeleteAsset(CheminCarteBoucle);
            }
            Directory.CreateDirectory(Path.GetDirectoryName(CheminCarteBoucle));
            if (!AssetDatabase.CopyAsset(CheminCartePrincipale, CheminCarteBoucle)) { Debug.LogError("Copie de la carte : la copie a échoué."); return; }
            EditorSceneManager.OpenScene(CheminCarteBoucle);
            Debug.Log($"Copie d'essai de la carte principale : {CheminCarteBoucle} (ouverte). Ta carte principale n'est pas touchée. " +
                      "Pose maintenant la mairie et le bureau du shérif (« Poser la mairie ici », « Poser le bureau du shérif ici »), puis Ctrl+S.");
        }

        [OutilRanch("Ranch/Boucle/Poser la mairie ici (objet sélectionné ou centre de la vue, copie de la carte)")]
        static void PoserMairie() => PoserGrandBatiment("La mairie", PrefabMairie, () => ConstruireModeleMairie(CreerMateriaux()), "Guichet de la mairie", PrefabEmployeeMairie);

        [OutilRanch("Ranch/Boucle/Poser le bureau du shérif ici (objet sélectionné ou centre de la vue, copie de la carte)")]
        static void PoserBureauSherif() => PoserGrandBatiment("Le bureau du shérif", PrefabBureauSherif, () => ConstruireModeleBureauSherif(CreerMateriaux()), "Bureau du shérif (place)", PrefabDuSherif);

        // Le prefab (créé la 1re fois, jamais écrasé ensuite) posé sur l'objet sélectionné ou au centre de la vue Scene, au sol, la façade (−Z
        // du modèle) tournée vers la vue ; un seul exemplaire (déjà posé : sélectionné).
        static void PoserGrandBatiment(string quoi, string nomPrefab, System.Func<Transform> construire, string place, System.Func<GameObject> personnage)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogError($"{quoi} : sortir du mode Play d'abord."); return; }
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.name != NomSceneBoucle)
            {
                Debug.LogError($"{quoi} : ouvre d'abord la copie d'essai de la carte (« Créer la copie d'essai de la carte principale ») : on ne touche pas à ta vraie carte.");
                return;
            }
            // (2026-12-03, Benjamin : « les bâtiments sont en l'air ») déjà posé : remis AU SOL là où il est (relancer l'outil après l'avoir
            // déplacé à la main) ; avant, la pose lisait le sol avec l'outil des enseignes (60 m sous la vue, puis le terrain de décor : 183 m)
            var deja = GameObject.Find(quoi);
            if (deja)
            {
                Undo.RecordObject(deja.transform, quoi);
                float avant = deja.transform.position.y;
                PoserAuSolDuJeu(deja.transform, out float ecart);
                PlacerPersonnage(scene, deja.transform, place, personnage);
                EditorSceneManager.MarkSceneDirty(scene);
                Selection.activeGameObject = deja;
                Debug.Log($"{quoi} : déjà posée : remise au sol ({avant:0.0} m → {deja.transform.position.y:0.0} m ; pente sous elle {ecart:0.0} m). Puis Ctrl+S.", deja);
                return;
            }
            var vue = SceneView.lastActiveSceneView;
            Vector3 ici;
            if (Selection.activeTransform && Selection.activeTransform.gameObject.scene == scene) ici = Selection.activeTransform.position;
            else if (vue) ici = vue.pivot;
            else { Debug.LogError($"{quoi} : sélectionne un objet de la scène (ou ouvre la vue Scene) pour dire où la poser."); return; }
            var prefab = PrefabModele(nomPrefab, construire, "Ville");
            var batiment = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            batiment.name = quoi;
            Vector3 versVue = vue ? ici - vue.camera.transform.position : Vector3.forward;
            versVue.y = 0f;
            batiment.transform.SetPositionAndRotation(ici, versVue.sqrMagnitude > 0.01f ? Quaternion.LookRotation(versVue.normalized) : Quaternion.identity);
            PoserAuSolDuJeu(batiment.transform, out float pente);
            PlacerPersonnage(scene, batiment.transform, place, personnage);
            Undo.RegisterCreatedObjectUndo(batiment, quoi);
            EditorSceneManager.MarkSceneDirty(scene);
            Selection.activeGameObject = batiment;
            if (vue) vue.Frame(new Bounds(batiment.transform.position, Vector3.one * 60f), false);
            Debug.Log($"{quoi} : posée à {batiment.transform.position} (pente sous elle {pente:0.0} m), la façade tournée vers ta vue. " +
                      "Déplace-la ou tourne-la à la main si besoin, puis relance l'outil pour la remettre au sol, et Ctrl+S.", batiment);
        }

        // ───── LES PERSONNAGES DES DEUX BÂTIMENTS (étape 3, 2026-12-03) : l'employée de la mairie (MenuMairie : les permis, honnêtement) et
        // le shérif (MenuSherif : les permis arrangés, la dette envers les Hill) ; de vrais personnages (fiche au hasard, corps, dialogue de
        // base ; jamais écrasés), posés à leur place dans le bâtiment (« Guichet de la mairie », « Bureau du shérif (place) ») ; déjà là :
        // remis à leur place (le bâtiment a pu bouger).
        static void PlacerPersonnage(UnityEngine.SceneManagement.Scene scene, Transform batiment, string nomPlace, System.Func<GameObject> prefabPersonnage)
        {
            Transform place = null;
            foreach (var t in batiment.GetComponentsInChildren<Transform>(true)) if (t.name == nomPlace) { place = t; break; }
            var prefab = prefabPersonnage();
            if (!place || !prefab) { Debug.LogWarning($"{batiment.name} : pas de place « {nomPlace} » ou pas de personnage : personne n'y est posé."); return; }
            var deja = GameObject.Find(prefab.name);
            var pnj = deja ? deja : (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            pnj.name = prefab.name;
            Undo.RecordObject(pnj.transform, nomPlace);
            pnj.transform.SetPositionAndRotation(place.position, place.rotation);
            if (!deja) Undo.RegisterCreatedObjectUndo(pnj, nomPlace);
        }

        const string CheminPnjEmployeeMairie = "Assets/Ranch/Prefabs/NPC/PnjEmployeeMairie.prefab";
        const string PrefabSherifBeckwood = "Assets/Ranch/Prefabs/NPC/PnjSherif.prefab";

        static GameObject PrefabEmployeeMairie()
        {
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(CheminPnjEmployeeMairie);
            if (deja) return deja;
            var fiche = FicheDeMarchand("Assets/Ranch/CreatorPersonnages/EmployeeMairie.asset", "Grace Miller",
                "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/EmployeeMairie.asset", "EmployeeMairie", new[]
            {
                ("Mairie de Beckwood, bonjour. Vous venez pour un permis ?", new[] { "Voir les permis", "Non, merci." }),
                ("Re-bonjour @NomJoueur. Un autre permis ?", new[] { "Voir les permis", "Pas aujourd'hui." }),
            });
            return PrefabDeMarchand(CheminPnjEmployeeMairie, "PnjEmployeeMairie", fiche, "Grace Miller", contenu => contenu.AddComponent<MenuMairie>());
        }

        static GameObject PrefabDuSherif()
        {
            var deja = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabSherifBeckwood);
            if (deja) return deja;
            var fiche = FicheDeMarchand("Assets/Ranch/CreatorPersonnages/Sherif.asset", "Shérif Wade Hill",
                "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/Sherif.asset", "Sherif", new[]
            {
                ("Shérif Hill. On peut toujours s'arranger, entre gens raisonnables.", new[] { "Parlons affaires", "Non, rien." }),
                ("Encore toi, @NomJoueur. Tu as réfléchi ?", new[] { "Parlons affaires", "Pas aujourd'hui." }),
            });
            return PrefabDeMarchand(PrefabSherifBeckwood, "PnjSherif", fiche, "Shérif Wade Hill", contenu => contenu.AddComponent<MenuSherif>());
        }

        // Au sol du JEU (TerrainJeu.Sol : les terrains où l'on marche, jamais le décor ni un toit), mesuré sous les 4 coins et le centre
        // de son emprise (ses maillages) : au plus haut, pour que rien ne s'enfonce ; son socle (2 m sous le sol du bâtiment) comble le bas.
        static void PoserAuSolDuJeu(Transform batiment, out float ecart)
        {
            Deplacable.EmpriseDe(batiment.gameObject, out var centre, out var taille);
            float haut = float.MinValue, bas = float.MaxValue;
            foreach (var (sx, sz) in new[] { (-0.5f, -0.5f), (0.5f, -0.5f), (0.5f, 0.5f), (-0.5f, 0.5f), (0f, 0f) })
            {
                Vector3 p = batiment.TransformPoint(new Vector3(centre.x + sx * taille.x, 0f, centre.y + sz * taille.y));
                float h = TerrainJeu.Sol(p, batiment.position.y);
                haut = Mathf.Max(haut, h);
                bas = Mathf.Min(bas, h);
            }
            ecart = haut - bas;
            var pos = batiment.position;
            batiment.position = new Vector3(pos.x, haut, pos.z);
        }

        // ───── LA MAIRIE : 30 × 18 m, 8,5 m de haut, sur un socle ; un portique à 4 colonnes, « CITY HALL », la tour de l'horloge, le
        // drapeau, une place devant ; dedans, le guichet (« Guichet de la mairie » : la place de l'employé) ─────
        static Transform ConstruireModeleMairie(Materiaux m)
        {
            var racine = new GameObject(PrefabMairie).transform;
            var pierre = MateriauExistant("PierreMairie", new Color(0.82f, 0.78f, 0.7f));
            var blanc = MateriauExistant("ColonneMairie", new Color(0.93f, 0.91f, 0.86f));
            var toit = MateriauExistant("ToitMairie", new Color(0.25f, 0.27f, 0.3f));
            var dalle = m.roche ? m.roche : pierre;
            const float L = 30f, P = 18f, H = 8.5f, E = 0.4f, S = 0.6f;   // S : le sol du bâtiment, sur son socle

            // (le socle déborde de 4 m devant : le portique est dessus)
            Bloc(PrimitiveType.Cube, "Socle", racine, new Vector3(0f, S - 1.3f, P / 2f - 1.5f), new Vector3(L + 2f, 2.6f, P + 5f), dalle);
            Bloc(PrimitiveType.Cube, "Marche 1", racine, new Vector3(0f, 0.1f, -5f), new Vector3(14f, 0.2f, 1f), dalle);
            Bloc(PrimitiveType.Cube, "Marche 2", racine, new Vector3(0f, 0.2f, -4.25f), new Vector3(14f, 0.4f, 0.5f), dalle);
            // les murs, la façade et sa grande porte (3,2 × 4 m)
            Bloc(PrimitiveType.Cube, "Mur du fond", racine, new Vector3(0f, S + H / 2f, P), new Vector3(L, H, E), pierre);
            Bloc(PrimitiveType.Cube, "Mur gauche", racine, new Vector3(-L / 2f, S + H / 2f, P / 2f), new Vector3(E, H, P), pierre);
            Bloc(PrimitiveType.Cube, "Mur droit", racine, new Vector3(L / 2f, S + H / 2f, P / 2f), new Vector3(E, H, P), pierre);
            const float porte = 3.2f, hautPorte = 4f;
            float cote = (L - porte) / 2f;
            Bloc(PrimitiveType.Cube, "Façade gauche", racine, new Vector3(-(porte + cote) / 2f, S + H / 2f, 0f), new Vector3(cote, H, E), pierre);
            Bloc(PrimitiveType.Cube, "Façade droite", racine, new Vector3((porte + cote) / 2f, S + H / 2f, 0f), new Vector3(cote, H, E), pierre);
            Bloc(PrimitiveType.Cube, "Au-dessus de la porte", racine, new Vector3(0f, S + (H + hautPorte) / 2f, 0f), new Vector3(porte, H - hautPorte, E), pierre);
            Bloc(PrimitiveType.Cube, "Sol", racine, new Vector3(0f, S + 0.03f, P / 2f), new Vector3(L - E, 0.06f, P - E), dalle);
            Bloc(PrimitiveType.Cube, "Toit", racine, new Vector3(0f, S + H + 0.2f, P / 2f), new Vector3(L + 1f, 0.4f, P + 1f), toit);
            // deux rangées de fenêtres
            foreach (float x in new[] { -12f, -8f, -4f, 4f, 8f, 12f })
            {
                Bloc(PrimitiveType.Cube, "Fenêtre", racine, new Vector3(x, S + 2.2f, -0.22f), new Vector3(1.6f, 2.2f, 0.05f), m.vitre, false);
                Bloc(PrimitiveType.Cube, "Fenêtre", racine, new Vector3(x, S + 5.8f, -0.22f), new Vector3(1.6f, 2.2f, 0.05f), m.vitre, false);
            }
            Bloc(PrimitiveType.Cube, "Fenêtre", racine, new Vector3(0f, S + 5.8f, -0.22f), new Vector3(1.6f, 2.2f, 0.05f), m.vitre, false);
            // le portique : 4 colonnes, l'entablement et le fronton
            foreach (float x in new[] { -6f, -2.6f, 2.6f, 6f })
                Bloc(PrimitiveType.Cylinder, "Colonne", racine, new Vector3(x, S + H / 2f, -1.4f), new Vector3(0.8f, H / 2f, 0.8f), blanc);
            Bloc(PrimitiveType.Cube, "Entablement", racine, new Vector3(0f, S + H + 0.3f, -1.2f), new Vector3(14f, 0.6f, 2f), blanc);
            Bloc(PrimitiveType.Cube, "Fronton", racine, new Vector3(0f, S + H + 1f, -1.1f), new Vector3(9f, 0.8f, 1.8f), blanc);
            Enseigne(racine, "CITY HALL", new Vector3(0f, S + H + 0.3f, -2.25f), 7f, new Vector2(13f, 0.9f), new Color(0.18f, 0.17f, 0.16f));
            // la tour de l'horloge
            Bloc(PrimitiveType.Cube, "Tour", racine, new Vector3(0f, S + H + 2.4f, 8f), new Vector3(4.5f, 4.4f, 4.5f), pierre);
            Bloc(PrimitiveType.Cube, "Toit de la tour", racine, new Vector3(0f, S + H + 4.9f, 8f), new Vector3(5.2f, 0.6f, 5.2f), toit);
            var cadran = Bloc(PrimitiveType.Cylinder, "Horloge", racine, new Vector3(0f, S + H + 2.8f, 5.72f), new Vector3(2.2f, 0.05f, 2.2f), blanc, false);
            cadran.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // le drapeau
            Bloc(PrimitiveType.Cylinder, "Mât", racine, new Vector3(-10f, 5f, -8f), new Vector3(0.15f, 5f, 0.15f), m.metal ? m.metal : blanc);
            Bloc(PrimitiveType.Cube, "Drapeau", racine, new Vector3(-9.2f, 9.2f, -8f), new Vector3(1.6f, 1f, 0.03f), MateriauExistant("DrapeauMairie", new Color(0.2f, 0.3f, 0.55f)), false);
            // la place devant, deux lampadaires
            Bloc(PrimitiveType.Cube, "Place", racine, new Vector3(0f, 0.03f, -12f), new Vector3(30f, 0.06f, 12f), dalle, false);
            foreach (float x in new[] { -8f, 8f })
            {
                Bloc(PrimitiveType.Cylinder, "Lampadaire", racine, new Vector3(x, 2f, -12f), new Vector3(0.18f, 2f, 0.18f), m.metal ? m.metal : toit);
                Bloc(PrimitiveType.Sphere, "Lampe", racine, new Vector3(x, 4.2f, -12f), Vector3.one * 0.5f, blanc, false);
            }
            // dedans : le guichet et la place de l'employé
            Bloc(PrimitiveType.Cube, "Guichet", racine, new Vector3(0f, S + 0.55f, 12f), new Vector3(8f, 1.1f, 0.8f), m.boisSombre);
            var poste = new GameObject("Guichet de la mairie").transform;
            poste.SetParent(racine, false);
            poste.localPosition = new Vector3(0f, S + 0.05f, 13f);
            poste.localRotation = Quaternion.LookRotation(Vector3.back);
            return racine;
        }

        // ───── LE BUREAU DU SHÉRIF : 20 × 14 m, une fausse façade de l'Ouest, le porche couvert, « SHERIFF » et l'étoile, deux cellules au
        // fond, le parking de ses voitures ; dedans, son bureau (« Bureau du shérif (place) ») ─────
        static Transform ConstruireModeleBureauSherif(Materiaux m)
        {
            var racine = new GameObject(PrefabBureauSherif).transform;
            var mur = MateriauExistant("MurSherif", new Color(0.55f, 0.42f, 0.3f));
            var bois = m.boisSombre;
            var toit = MateriauExistant("ToitMairie", new Color(0.25f, 0.27f, 0.3f));
            var metal = m.metal ? m.metal : toit;
            var or = MateriauExistant("EtoileSherif", new Color(0.85f, 0.68f, 0.25f));
            const float L = 20f, P = 14f, H = 5f, E = 0.3f, S = 0.25f;

            Bloc(PrimitiveType.Cube, "Socle", racine, new Vector3(0f, S - 1.1f, P / 2f), new Vector3(L + 1f, 2.2f, P + 1f), m.roche ? m.roche : mur);
            Bloc(PrimitiveType.Cube, "Mur du fond", racine, new Vector3(0f, S + H / 2f, P), new Vector3(L, H, E), mur);
            Bloc(PrimitiveType.Cube, "Mur gauche", racine, new Vector3(-L / 2f, S + H / 2f, P / 2f), new Vector3(E, H, P), mur);
            Bloc(PrimitiveType.Cube, "Mur droit", racine, new Vector3(L / 2f, S + H / 2f, P / 2f), new Vector3(E, H, P), mur);
            const float porte = 2.4f, hautPorte = 3f;
            float cote = (L - porte) / 2f;
            Bloc(PrimitiveType.Cube, "Façade gauche", racine, new Vector3(-(porte + cote) / 2f, S + H / 2f, 0f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Façade droite", racine, new Vector3((porte + cote) / 2f, S + H / 2f, 0f), new Vector3(cote, H, E), mur);
            Bloc(PrimitiveType.Cube, "Au-dessus de la porte", racine, new Vector3(0f, S + (H + hautPorte) / 2f, 0f), new Vector3(porte, H - hautPorte, E), mur);
            Bloc(PrimitiveType.Cube, "Fausse façade", racine, new Vector3(0f, S + H + 1.1f, 0f), new Vector3(L, 2.2f, E), mur);
            Bloc(PrimitiveType.Cube, "Sol", racine, new Vector3(0f, S + 0.03f, P / 2f), new Vector3(L - E, 0.06f, P - E), bois);
            Bloc(PrimitiveType.Cube, "Toit", racine, new Vector3(0f, S + H + 0.1f, P / 2f), new Vector3(L + 0.4f, 0.2f, P + 0.4f), toit);
            Enseigne(racine, "SHERIFF", new Vector3(0f, S + H + 1.3f, -0.2f), 6f, new Vector2(12f, 1.4f), new Color(0.97f, 0.9f, 0.7f));
            var etoile = Bloc(PrimitiveType.Cylinder, "Étoile", racine, new Vector3(-7.5f, S + H + 1.2f, -0.2f), new Vector3(1.3f, 0.05f, 1.3f), or, false);
            etoile.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // le porche couvert, sur 4 poteaux
            Bloc(PrimitiveType.Cube, "Plancher du porche", racine, new Vector3(0f, S - 0.05f, -1.8f), new Vector3(L, 0.3f, 3.6f), bois);
            Bloc(PrimitiveType.Cube, "Auvent", racine, new Vector3(0f, S + 3.3f, -1.8f), new Vector3(L + 0.4f, 0.15f, 3.8f), toit);
            foreach (float x in new[] { -9.6f, -4f, 4f, 9.6f })
                Bloc(PrimitiveType.Cube, "Poteau", racine, new Vector3(x, S + 1.65f, -3.5f), new Vector3(0.2f, 3.3f, 0.2f), bois);
            // les fenêtres à barreaux
            foreach (float x in new[] { -6f, 6f })
            {
                Bloc(PrimitiveType.Cube, "Fenêtre", racine, new Vector3(x, S + 1.8f, -0.17f), new Vector3(1.6f, 1.4f, 0.05f), m.vitre, false);
                for (int i = 0; i < 4; i++)
                    Bloc(PrimitiveType.Cube, "Barreau", racine, new Vector3(x - 0.6f + i * 0.4f, S + 1.8f, -0.22f), new Vector3(0.05f, 1.4f, 0.05f), metal, false);
            }
            // dedans : son bureau, sa place, et deux cellules au fond
            Bloc(PrimitiveType.Cube, "Bureau", racine, new Vector3(-4f, S + 0.4f, 4f), new Vector3(2.4f, 0.8f, 1.1f), bois);
            var place = new GameObject("Bureau du shérif (place)").transform;
            place.SetParent(racine, false);
            place.localPosition = new Vector3(-4f, S + 0.05f, 5f);
            place.localRotation = Quaternion.LookRotation(Vector3.back);
            Bloc(PrimitiveType.Cube, "Mur des cellules", racine, new Vector3(0f, S + H / 2f, 11.5f), new Vector3(E, H, 5f), mur);
            foreach (float debut in new[] { -9.6f, 0.4f })
                for (int i = 0; i < 19; i++)
                    Bloc(PrimitiveType.Cube, "Barreau de cellule", racine, new Vector3(debut + i * 0.5f, S + 1.4f, 9f), new Vector3(0.06f, 2.8f, 0.06f), metal);
            // le parking de ses voitures, à droite
            var bitume = MateriauExistant("RouteEssai", new Color(0.24f, 0.24f, 0.25f));
            Bloc(PrimitiveType.Cube, "Parking", racine, new Vector3(15f, 0.03f, 3f), new Vector3(8f, 0.06f, 12f), bitume, false);
            foreach (float z in new[] { -1f, 3f, 7f })
                Bloc(PrimitiveType.Cube, "Ligne", racine, new Vector3(15f, 0.07f, z), new Vector3(7f, 0.01f, 0.12f), MateriauExistant("LigneBlanche", Color.white), false);
            Bloc(PrimitiveType.Cylinder, "Mât", racine, new Vector3(-11.5f, 4f, -4.5f), new Vector3(0.12f, 4f, 0.12f), metal);
            Bloc(PrimitiveType.Cube, "Drapeau", racine, new Vector3(-10.8f, 7.4f, -4.5f), new Vector3(1.3f, 0.8f, 0.03f), MateriauExistant("DrapeauMairie", new Color(0.2f, 0.3f, 0.55f)), false);
            return racine;
        }

        // Une enseigne : du texte (TextMeshPro, police des titres) posé sur la façade.
        static void Enseigne(Transform parent, string texte, Vector3 position, float taille, Vector2 cadre, Color couleur)
        {
            var objet = new GameObject($"Enseigne {texte}");
            objet.transform.SetParent(parent, false);
            objet.transform.localPosition = position;
            var t = objet.AddComponent<TextMeshPro>();
            t.text = texte;
            t.font = StyleRanch.Titre ? StyleRanch.Titre : t.font;
            t.fontSize = taille;
            t.alignment = TextAlignmentOptions.Center;
            t.color = couleur;
            t.rectTransform.sizeDelta = cadre;
            t.enableWordWrapping = false;
        }
    }
}

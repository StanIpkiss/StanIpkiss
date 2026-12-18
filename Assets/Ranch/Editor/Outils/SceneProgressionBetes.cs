using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // LA PROGRESSION AVEC LES BÊTES (2026-12-16, Docs/NegociationBoucherie.md) : dans sa scène (la même que la négociation), au sud de la rue, un
    // tableau : quatre étapes côte à côte, et pour chacune ses bêtes, son foin, son eau puis son pâturage équipé (barrière vers la rue).
    // Chaque chose a sa pancarte (nom, prix, contenance, lus dans ReglagesRanch et les prefabs). Les prefabs ne sont pas modifiés.
    public static partial class ConstructeurScene
    {
        const string CleProgression = "Ranch.EssaiProgressionBetes";

        [OutilRanch("Ranch/Essais/TOUT LANCER : la progression avec les bêtes")]
        static void ToutLancerProgression()
        {
            if (Application.isPlaying && EssaiProgressionBetes.Instance)
            {
                FenetreProgressionBetes.Ouvrir();
                EssaiProgressionBetes.Instance.ToutLancer();
                EssaiProgressionBetes.Instance.AllerA(0);
                return;
            }
            if (ApresLePlay(ToutLancerProgression)) return;
            SessionState.SetBool(CleProgression, true);
            LancerSceneNegociation(true);
            if (!EditorApplication.isPlayingOrWillChangePlaymode) { SessionState.EraseBool(CleProgression); return; }   // (annulé)
            FenetreProgressionBetes.Ouvrir();
        }

        [InitializeOnLoadMethod]
        static void SuivreProgression() => EditorApplication.playModeStateChanged += etat =>
        {
            if (etat != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(CleProgression, false)) return;
            SessionState.EraseBool(CleProgression);
            void Attendre()
            {
                if (Application.isPlaying && (!EssaiProgressionBetes.Instance || Time.timeSinceLevelLoad < 1.5f)) return;
                EditorApplication.update -= Attendre;
                if (!Application.isPlaying) return;
                EssaiProgressionBetes.Instance.ToutLancer();
                EssaiProgressionBetes.Instance.AllerA(0);
            }
            EditorApplication.update += Attendre;
        };

        // LE TABLEAU (2026-12-16, Benjamin : « que les pâturages ça soit plus explicite, qu'on comprenne avec l'évolution ; là c'est un peu le
        // bazar ») : une BANDE par étape, trois RANGÉES toujours dans le même ordre depuis la rue (Bêtes, Foin, Eau), puis le pâturage. John
        // regarde vers le sud : l'étape 1 est à sa GAUCHE (x le plus grand). Les objets se rangent d'après leur taille mesurée.
        const float AvantPaturages = -24f;   // la ligne des barrières
        const float BordRue = 7.5f, ProfondeurRangee = 8f;
        static readonly float[] CentresBandes = { 54f, 29f, -3f, -40f }, LargeursBandes = { 20f, 26f, 34f, 36f };
        static readonly (string nom, float z, Color couleur)[] Rangees =
        {
            ("Bêtes", 0.5f, new Color(0.52f, 0.36f, 0.27f)),
            ("Foin", -8.5f, new Color(0.74f, 0.62f, 0.33f)),
            ("Eau", -17.5f, new Color(0.36f, 0.53f, 0.63f)),
        };

        // Les quatre étapes et les transports ; rend ton pâturage (le 4e, celui de la négociation).
        static Transform ConstruireProgressionBetes(Materiaux m, ReglagesRanch reglages, UnityEngine.SceneManagement.Scene scene, ZoneRanch zone)
        {
            const int Betes = 0, Foin = 1, Eau = 2;
            var foin = AssetDatabase.LoadAssetAtPath<Nourriture>($"{DossierNourritures}/FoinMoyen.asset");
            var choses = new List<(int etape, string nom, Transform objet)>();

            GameObject Poser(string prefab, string nom, Vector3 position, float angle)
            {
                var modele = TrouverPrefab(prefab);
                if (!modele) { Debug.LogWarning($"Progression : il manque le prefab {prefab}."); return null; }
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(modele, scene);
                objet.name = nom;
                objet.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
                objet.SetActive(true);
                return objet;
            }
            T Dans<T>(string prefab) where T : Component { var p = TrouverPrefab(prefab); return p ? p.GetComponentInChildren<T>(true) : null; }
            string Dollars(int prix) => prix >= 1000 ? $"{prix / 1000} {prix % 1000:000} $" : $"{prix} $";
            // ce que l'objet change : « 10 → 20 L » (avant : 0 au premier, ou pareil qu'avant : la valeur seule)
            string Change(float avant, float apres, string unite) =>
                avant > 0f && Mathf.RoundToInt(avant) != Mathf.RoundToInt(apres) ? $"{avant:0} → {apres:0} {unite}" : $"{apres:0} {unite}";
            // une pancarte qu'on lit en regardant vers le sud (John arrive de la rue) ; « leve » : au-dessus de la clôture
            void Pancarte(float x, float z, string nom, string detail, float echelle = 1.2f, float leve = 0f)
            {
                var racine = PancarteVitrine(m, x, z, echelle, nom, detail);
                racine.SetPositionAndRotation(new Vector3(x, leve, z), Quaternion.Euler(0f, 180f, 0f));
                if (leve > 0f) Bloc(PrimitiveType.Cube, "Pied", racine, new Vector3(0f, -leve / echelle / 2f, 0.03f), new Vector3(0.06f, leve / echelle, 0.04f), m.boisSombre, false);
            }

            // ───── les rangées : où poser le prochain objet de chaque étape (de gauche à droite pour John, donc vers l'ouest) ─────
            var libre = new float[4, 3];
            for (int i = 0; i < 4; i++)
                for (int r = 0; r < 3; r++) libre[i, r] = CentresBandes[i] + LargeursBandes[i] / 2f - 1.5f;
            void Ranger(int etape, int rangee, params GameObject[] ensemble)
            {
                var boite = BoiteVitrine(ensemble[0]);
                foreach (var o in ensemble) boite.Encapsulate(BoiteVitrine(o));
                float large = Mathf.Max(LargeurPancarte * 1.2f, boite.size.x), centre = libre[etape, rangee] - large / 2f;
                foreach (var o in ensemble) o.transform.position += new Vector3(centre - boite.center.x, 0f, Rangees[rangee].z - boite.center.z);
                libre[etape, rangee] -= large + 1.2f;
                if (libre[etape, rangee] < CentresBandes[etape] - LargeursBandes[etape] / 2f)
                    Debug.LogWarning($"Progression : la rangée {Rangees[rangee].nom} de l'étape {etape + 1} dépasse de sa bande ({ensemble[0].name}).");
            }
            // l'objet dans sa rangée, sa pancarte juste devant lui
            GameObject Exposer(int etape, int rangee, string prefab, string nom, string detail, float angle, float hauteur = 0.05f)
            {
                var objet = Poser(prefab, nom, Vector3.up * hauteur, angle);
                if (!objet) return null;
                Ranger(etape, rangee, objet);
                var boite = BoiteVitrine(objet);
                Pancarte(boite.center.x, boite.max.z + 0.5f, nom, detail);
                choses.Add((etape, nom, objet.transform));
                return objet;
            }

            var noms = new[] { "Étape 1 : tu débutes", "Étape 2 : ça grandit", "Étape 3 : un vrai ranch", "Étape 4 : gros éleveur" };
            int BetesA(int i) => i < 0 ? 0 : reglages.Niveau(i + 1).maxBetes;

            // ───── le sol de chaque bande, ses trois rangées de couleur, son grand panneau au bord de la rue ─────
            for (int i = 0; i < 4; i++)
            {
                float x = CentresBandes[i], large = LargeursBandes[i];
                var reperes = new GameObject($"Étape {i + 1} : repères").transform;
                void Sol(string nom, float z, float profondeur, float haut, Material materiau) =>
                    Bloc(PrimitiveType.Cube, nom, reperes, new Vector3(x, haut / 2f, z), new Vector3(large, haut, profondeur), materiau, false);
                Sol("Bande", (BordRue + AvantPaturages) / 2f, BordRue - AvantPaturages, 0.012f, m.terre);
                foreach (var (nom, z, couleur) in Rangees)
                {
                    Sol($"Rangée {nom}", z, ProfondeurRangee, 0.022f, MateriauExistant($"RangeeEssai{nom}", couleur));
                    // son nom, écrit par terre, au coin droit de la rangée
                    var ecrit = new GameObject($"Au sol {nom}").transform;
                    ecrit.SetParent(reperes, false);
                    ecrit.SetPositionAndRotation(new Vector3(x - large / 2f + 2.8f, 0.03f, z + ProfondeurRangee / 2f - 1.1f), Quaternion.LookRotation(Vector3.down, Vector3.back));
                    TexteVitrine(ecrit, nom, Vector3.zero, new Vector2(5f, 1.8f), 16f, StyleRanch.CremeClair, true);
                }

                var panneau = new GameObject($"Panneau étape {i + 1}").transform;
                foreach (float cote in new[] { -1f, 1f })
                    Bloc(PrimitiveType.Cube, "Poteau", panneau, new Vector3(cote * 2.7f, 2f, 0.06f), new Vector3(0.14f, 4f, 0.08f), m.boisSombre, false);
                Bloc(PrimitiveType.Cube, "Planche", panneau, new Vector3(0f, 3.2f, 0.03f), new Vector3(5.8f, 1.8f, 0.05f), m.boisSombre, false);
                TexteVitrine(panneau, noms[i], new Vector3(0f, 3.75f, -0.005f), new Vector2(5.3f, 0.5f), 5f, StyleRanch.CremeClair, true);
                TexteVitrine(panneau, Change(BetesA(i - 1), BetesA(i), "bêtes"), new Vector3(0f, 3.18f, -0.005f), new Vector2(5.3f, 0.7f), 7f, StyleRanch.CremeClair, false);
                TexteVitrine(panneau, $"Pâturage niveau {i + 1} · {Dollars(reglages.Niveau(i + 1).prix)}", new Vector3(0f, 2.6f, -0.005f), new Vector2(5.3f, 0.4f), 3.5f, StyleRanch.Creme, false);
                panneau.SetPositionAndRotation(new Vector3(x, 0f, BordRue - 0.6f), Quaternion.Euler(0f, 180f, 0f));
            }

            // ───── les quatre pâturages : la pancarte de l'abreuvoir et du râtelier est à côté d'eux, au-dessus de la clôture ─────
            float Reserve(string prefab) => Dans<Abreuvoir>(prefab) is { } a ? a.Capacite + (a.RelieALaSource ? a.CapaciteCiterne : 0f) : 0f;
            float eauSimple = Reserve("AbreuvoirSimple"), eauDouble = Reserve("AbreuvoirDouble"), eauSource = Reserve("AbreuvoirSource");
            var paturages = new Paturage[4];
            var modeleRatelier = Dans<Ratelier>("Ratelier");
            void Equipement(int etape, Component objet, string nom, string detail)
            {
                if (!objet) return;
                var boite = BoiteVitrine(objet.gameObject);
                Pancarte(boite.center.x, boite.max.z + 0.4f, nom, detail, 1.4f, 1f);
                choses.Add((etape, nom, objet.transform));
            }
            for (int i = 0; i < 4; i++)
            {
                var niveau = reglages.Niveau(i + 1);
                float x = CentresBandes[i];
                var objet = Poser(NomPrefabTerrain(i + 1), i == 3 ? "Ton pâturage" : $"Pâturage de l'étape {i + 1}",
                    new Vector3(x, 0f, AvantPaturages - niveau.taille.y / 2f), 180f);
                if (!objet) return null;
                var paturage = paturages[i] = objet.GetComponent<Paturage>();

                var ratelier = objet.GetComponentInChildren<Ratelier>(true);
                if (ratelier && i > 0) Regler(ratelier, "amelioration", p => p.intValue = 1);
                if (modeleRatelier)
                    Equipement(i, ratelier, i == 0 ? "Petit râtelier" : "Grand râtelier", i == 0 ? $"offert · {modeleRatelier.ContenancePetit:0} de foin"
                        : $"{Dollars(reglages.prixGrandRatelier)} · {Change(i == 1 ? modeleRatelier.ContenancePetit : 0f, modeleRatelier.ContenanceGrand, "de foin")}");

                var simple = objet.GetComponentInChildren<Abreuvoir>(true);
                if (!simple) { Debug.LogWarning($"Progression : pas d'abreuvoir dans {objet.name}."); continue; }
                if (i == 0) { Equipement(i, simple, "Abreuvoir simple", $"{Dollars(reglages.prixAbreuvoirSimple)} · {eauSimple:0} L"); continue; }

                // l'abreuvoir du prefab (simple) est remplacé ; le 4e pâturage a le double ET celui de la source
                Vector3 ici = objet.transform.InverseTransformPoint(simple.transform.position);
                Quaternion sens = simple.transform.rotation;
                Abreuvoir Mettre(string prefab, string nom, Vector3 place)
                {
                    var a = Poser(prefab, nom, objet.transform.TransformPoint(place), 0f);
                    if (!a) return null;
                    a.transform.rotation = sens;
                    a.transform.SetParent(objet.transform, true);
                    return a.GetComponentInChildren<Abreuvoir>(true);
                }
                var nouveau = Mettre(i == 2 ? "AbreuvoirSource" : "AbreuvoirDouble", i == 2 ? "Abreuvoir relié à la source" : "Abreuvoir double", ici);
                var second = i == 3 ? Mettre("AbreuvoirSource", "Abreuvoir relié à la source", new Vector3(11f, ici.y, ici.z)) : null;
                if (!nouveau) continue;
                simple.gameObject.SetActive(false);
                Lier(paturage, "abreuvoir", nouveau);
                if (i == 1) Equipement(i, nouveau, "Abreuvoir double", $"{Dollars(reglages.prixAbreuvoirDouble)} · {Change(eauSimple, eauDouble, "L")}");
                if (i == 2) Equipement(i, nouveau, "Relié à la source", $"{Dollars(reglages.prixAbreuvoirSource)} · {Change(eauDouble, eauSource, "L")}");
                if (i == 3)
                {
                    Equipement(i, nouveau, "Abreuvoir double", $"{Dollars(reglages.prixAbreuvoirDouble)} · {eauDouble:0} L");
                    Equipement(i, second, "Relié à la source", $"{Dollars(reglages.prixAbreuvoirSource)} · {Change(eauSource, eauDouble + eauSource, "L en tout")}");
                }
            }

            // ───── l'eau : la source en premier à chaque étape, puis ce qui sert à la porter ─────
            var sources = new GameObject[4];
            for (int i = 0; i < 4; i++) sources[i] = Exposer(i, Eau, "Source", "Source", "", 0f, 0f);
            float Litres(string prefab) => Dans<Recipient>(prefab) is { } r ? r.Capacite : 0f;
            Exposer(0, Eau, "Seau", "Seau", $"{Dollars(reglages.prixSeau)} · {Litres("Seau"):0} L", 0f);
            Exposer(0, Eau, "Bonbonne", "Bonbonne", $"{Dollars(reglages.prixBonbonne)} · {Change(Litres("Seau"), Litres("Bonbonne"), "L")}", 0f);
            Exposer(2, Eau, "VoitureCiterne", "Voiture citerne",
                $"{Dollars(reglages.prixCiterne)} · {Change(Litres("Bonbonne"), Dans<Citerne>("VoitureCiterne") is { } c ? c.Capacite : 0f, "L")}", 90f);

            // ───── le foin : la grange en premier à chaque étape (sa brouette à sa place dedans), puis le quad ─────
            var granges = new Grange[4];
            var brouettes = new Brouette[4];
            var modeleBrouette = Dans<Brouette>("Brouette");
            float foinSimple = modeleBrouette ? modeleBrouette.ContenanceSimple : 0f, foinMoyenne = modeleBrouette ? modeleBrouette.ContenanceMoyenne : 0f;
            for (int i = 0; i < 4; i++)
            {
                var objet = Poser("GrangeCompacte", $"Grange de l'étape {i + 1}", Vector3.zero, 0f);
                var grange = granges[i] = objet ? objet.GetComponentInChildren<Grange>(true) : null;
                if (!grange) continue;
                if (foin) Lier(grange, "nourritureDepart", foin);
                Ranger(i, Foin, objet);
                var boite = BoiteVitrine(objet);
                var place = grange.EmplacementBrouette;
                float brouetteX = place ? place.position.x : boite.center.x;
                // (le bac et la brouette sont côte à côte : chacun sa pancarte)
                Pancarte(brouetteX < boite.center.x ? boite.max.x - 1.2f : boite.min.x + 1.2f, boite.max.z + 0.5f, "Grange", Dollars(reglages.prixGrange));
                if (!place || i == 2) continue;   // (étape 3 : le quad)
                var b = Poser("Brouette", i == 1 ? "Brouette moyenne" : "Brouette", place.position, 0f);
                if (!b) continue;
                b.transform.rotation = place.rotation;
                brouettes[i] = b.GetComponent<Brouette>();
                string detail = i == 1 ? $"{Dollars(reglages.prixBrouetteMoyenne)} · {Change(foinSimple, foinMoyenne, "de foin")}" : $"{Dollars(reglages.prixBrouette)} · {foinSimple:0} de foin";
                Pancarte(brouetteX, boite.max.z + 0.5f, b.name, detail);
                choses.Add((i, b.name, b.transform));
            }
            Exposer(2, Foin, "Quad", "Quad avec remorque", $"{Dollars(reglages.prixQuad)} · {Change(foinMoyenne, Dans<QuadFoin>("Quad") is { } q ? q.Capacite : 0f, "de foin")}", 0f);

            // ───── les bêtes : le lasso, puis les vans (étape 4 : rien de nouveau dans le jeu, la rangée reste vide) ─────
            void Attelage(int etape, string prefabVan, string nomVan, string detail)
            {
                var pickUp = Poser("PickUp4x4", $"Pick-up de l'étape {etape + 1}", Vector3.up * 0.05f, 90f);
                var van = Poser(prefabVan, nomVan, Vector3.up * 0.05f, 90f);
                if (!pickUp || !van) return;
                // derrière le pick-up, pas accroché ([E] sur le van l'accroche)
                van.transform.position += Vector3.right * (BoiteVitrine(pickUp).min.x - BoiteVitrine(van).max.x - 0.3f);
                Ranger(etape, Betes, pickUp, van);
                libre[etape, Betes] -= 2.5f;   // la place de la rampe
                var devant = BoiteVitrine(pickUp);
                var derriere = BoiteVitrine(van);
                Pancarte(devant.center.x, devant.max.z + 0.5f, "Pick-up", "il tire le van");
                Pancarte(derriere.center.x, derriere.max.z + 0.5f, nomVan, detail);
                choses.Add((etape, "Pick-up", pickUp.transform));
                choses.Add((etape, nomVan, van.transform));
            }
            int places = Dans<Remorque>("Remorque") is { } petit ? petit.PlacesBetes : 0;
            Exposer(0, Betes, "Lasso", "Lasso", Dollars(reglages.prixLasso), 0f);
            Attelage(1, "Remorque", "Van à bêtes", $"{Dollars(reglages.prixRemorqueBetail)} · {places} bêtes");
            Exposer(1, Betes, "Cheval", "Cheval", "avec le lasso", 0f);
            Exposer(1, Betes, "Selle", "Selle", Dollars(reglages.prixSelle), 0f, 0.1f);
            PrefabGrandVan(m);
            Attelage(2, "GrandVan", "Grand van", $"{Change(places, Dans<Remorque>("GrandVan") is { } grand ? grand.PlacesBetes : 0f, "bêtes")} · pas encore en vente");

            // ───── étape 4 : un employé, entre l'eau et le foin ─────
            Employe employe = null;
            var graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueCandidat);
            if (graphe)
            {
                float x = CentresBandes[3] - 2f, z = (Rangees[Foin].z + Rangees[Eau].z) / 2f;
                Candidat(reglages, graphe, AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues), "Earl", new Vector3(x, 0f, z), 85);
                HabillerCandidats();
                employe = Object.FindAnyObjectByType<Employe>();
                Pancarte(x + 1.8f, z + 0.5f, "Un employé", "il apporte l'eau et le foin");
                if (employe)
                {
                    employe.transform.rotation = Quaternion.identity;   // (face à la rue)
                    choses.Add((3, "Employé", employe.transform));
                }
            }
            else Debug.LogWarning("Progression : pas de dialogue des candidats (lance une fois « TOUT LANCER : le recrutement ») : pas d'employé à l'étape 4.");

            // ───── l'essai ─────
            var essai = new GameObject("Essai de la progression avec les bêtes").AddComponent<EssaiProgressionBetes>();
            Regler(essai, "etapes", p =>
            {
                p.arraySize = 4;
                for (int i = 0; i < 4; i++)
                {
                    var e = p.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("nom").stringValue = noms[i];
                    e.FindPropertyRelative("paturage").objectReferenceValue = paturages[i];
                    e.FindPropertyRelative("depart").vector3Value = new Vector3(CentresBandes[i], 0.05f, 13.5f);
                }
            });
            Regler(essai, "choses", p =>
            {
                p.arraySize = choses.Count;
                for (int i = 0; i < choses.Count; i++)
                {
                    var e = p.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("etape").intValue = choses[i].etape;
                    e.FindPropertyRelative("nom").stringValue = choses[i].nom;
                    e.FindPropertyRelative("objet").objectReferenceValue = choses[i].objet;
                }
            });
            if (foin) Lier(essai, "foin", foin);
            if (brouettes[1]) Lier(essai, "brouetteMoyenne", brouettes[1]);
            if (employe) Lier(essai, "employe", employe);
            if (zone) Lier(essai, "terrain", zone);
            if (Dans<Recipient>("Seau") is { } seau) Lier(essai, "modeleSeau", seau);
            if (sources[3]) Lier(essai, "source", sources[3].GetComponentInChildren<Source>(true));
            if (granges[3]) Lier(essai, "grange", granges[3]);
            if (brouettes[3]) Lier(essai, "brouetteEmploye", brouettes[3]);
            return paturages[3].transform;
        }
    }

    // LA PROGRESSION EN DIRECT (méthode de debug) : aller d'une étape à l'autre, voir où en sont l'eau et le foin.
    public class FenetreProgressionBetes : EditorWindow
    {
        [OutilRanch("Ranch/Essais/La progression avec les bêtes, en direct")]
        public static void Ouvrir() => GetWindow<FenetreProgressionBetes>("Progression : en direct");

        Vector2 defile;

        void OnInspectorUpdate() => Repaint();

        void OnGUI()
        {
            var essai = EssaiProgressionBetes.Instance;
            if (!Application.isPlaying || !essai) { EditorGUILayout.HelpBox("Lance « TOUT LANCER : la progression avec les bêtes » : l'état s'affiche ici pendant le Play.", MessageType.Info); return; }
            defile = EditorGUILayout.BeginScrollView(defile);
            if (!essai.Lance && GUILayout.Button("Remplir les 4 pâturages de bêtes", GUILayout.Height(32f))) essai.ToutLancer();
            EditorGUILayout.LabelField("Aller à une étape", EditorStyles.boldLabel);
            for (int i = 0; i < essai.Etapes.Count; i++)
            {
                var e = essai.Etapes[i];
                if (GUILayout.Button(e.nom, GUILayout.Height(30f))) essai.AllerA(i);
                EditorGUILayout.LabelField(EssaiProgressionBetes.Etat(e.paturage), EditorStyles.wordWrappedMiniLabel);
                // ce qu'il y a dans cette étape
                int surLaLigne = 0;
                EditorGUILayout.BeginHorizontal();
                foreach (var chose in essai.Choses)
                {
                    if (chose.etape != i) continue;
                    if (surLaLigne == 3) { EditorGUILayout.EndHorizontal(); EditorGUILayout.BeginHorizontal(); surLaLigne = 0; }
                    if (GUILayout.Button(chose.nom, EditorStyles.miniButton)) essai.AllerVoir(chose);
                    surLaLigne++;
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.Space();
            }
            if (essai.Employe && essai.Lance) EditorGUILayout.LabelField($"L'employé (étape 4) : {essai.Employe.Activite}", EditorStyles.wordWrappedLabel);

            var nego = EssaiNegociation.Instance;
            if (nego)
            {
                EditorGUILayout.Space();
                EditorGUILayout.BeginHorizontal();
                GUILayout.Label($"Vitesse : ×{nego.Vitesse:0.#}", GUILayout.Width(90f));
                foreach (float v in new[] { 1f, 3f, 6f }) if (GUILayout.Button($"×{v:0}")) nego.ChangerVitesse(v);
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.LabelField("Journal : Logs/Tests/progression_betes.txt", EditorStyles.miniLabel);
            EditorGUILayout.EndScrollView();
        }
    }
}

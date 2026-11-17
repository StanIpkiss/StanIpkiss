using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La ferme de Stanley, le père de John : là où commence le jeu, dans la carte principale (le tutoriel n'en
    // ouvrira qu'une partie). Une toute petite ferme, rien que des poules : sa maison (le PC, l'armoire, le lit), un
    // petit poulailler et ses poules, la source, et Stanley devant chez lui. Réutilise les prefabs du jeu.
    public static partial class ConstructeurScene
    {
        // Plan de la ferme (repère : le centre de la cour, nord = +Z) : la maison à l'ouest, le poulailler à l'est, la
        // source au sud-est ; John arrive au sud, par la route.
        static readonly Vector3 MaisonDansFerme = new Vector3(-7f, 0f, 3f);
        static readonly Vector3 PoulaillerDansFerme = new Vector3(6f, 0f, 4f);
        static readonly Vector3 SourceDansFerme = new Vector3(7f, 0f, -5f);
        static readonly Vector3 StanleyDansFerme = new Vector3(-4.5f, 0f, -5.5f);
        static readonly Vector3 JohnDansFerme = new Vector3(0f, 0.05f, -11f);
        static readonly Vector2 TailleFermeStanley = new Vector2(30f, 24f);
        // La maison (prefab MaisonStanley) : plus grande que celle du ranch, avec un porche ; le lit dans son repère,
        // contre le mur du fond, à gauche de la porte.
        const float LargeurMaisonStanley = 9f, ProfondeurMaisonStanley = 7f;
        static readonly Vector3 LitDansMaisonStanley = new Vector3(-3f, 0f, -2.35f);
        // La clôture blanche autour de la ferme (repère de la ferme) et sa barrière au sud, face à la route.
        static readonly Vector2 ClotureFermeStanley = new Vector2(34f, 28f);
        // Les poules, dans l'enclos du poulailler (repère du poulailler : la cabane est au fond, vers +Z).
        static readonly Vector3[] PoulesStanley =
        {
            new Vector3(-0.7f, 0f, -0.8f), new Vector3(0.7f, 0f, -0.8f), new Vector3(-0.6f, 0f, 0f), new Vector3(0.6f, 0f, 0f),
        };

        // Où John commence, pour une ferme centrée sur « centre ».
        static Vector3 DepartJohn(Vector3 centre) => centre + JohnDansFerme;

        // La ferme centrée sur « centre ». À construire après le joueur et son interface (le lit s'y branche).
        static void ConstruireFermeStanley(Materiaux m, ReglagesRanch reglages, Temps temps, Transform canvas, Vector3 centre)
        {
            // La maison de Stanley (prefab MaisonStanley : la maison du ranch en plus grand, avec un porche ; le PC,
            // l'armoire sur le porche, le lit), la porte vers la cour.
            // Stanley n'a PAS de PC, et sa ferme n'est pas une propriété du joueur (2026-11-17, Benjamin : « Stan n'a pas de PC » ; le
            // terrain du joueur, c'est « Ton terrain », en face) : ni poste de gestion, ni ZoneRanch.
            var maison = InstancierPrefab("MaisonStanley", () =>
            {
                var modele = ConstruireModeleMaison(m, reglages, "MaisonStanley", LargeurMaisonStanley, ProfondeurMaisonStanley, true);
                RetirerPC(modele);
                return modele;
            }, centre + MaisonDansFerme, Quaternion.LookRotation(Vector3.back), DossierFerme);
            maison.name = "MaisonStanley";
            ConstruireLit(temps, maison, LitDansMaisonStanley, Quaternion.identity);
            ConstruireClotureFerme(centre);

            ConstruirePoulaillerStanley(reglages, centre + PoulaillerDansFerme);
            ConstruireSource(m, reglages, centre + SourceDansFerme);
            // Stanley, devant chez lui, tourné vers la cour où arrive John.
            ConstruirePnj(m, "Stanley", centre + StanleyDansFerme, DepartJohn(centre), m.toile);
        }

        // La clôture blanche autour de la ferme, et au milieu du côté sud (vers la route) une barrière de pâturage
        // (prefab Barriere, fermée au départ) entre deux grands poteaux.
        static void ConstruireClotureFerme(Vector3 centre)
        {
            var cloture = new GameObject("ClotureFerme").transform;
            cloture.position = centre;
            var blanc = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));
            float x = ClotureFermeStanley.x / 2f, z = ClotureFermeStanley.y / 2f;
            Troncon(cloture, new Vector3(-x, 0f, z), new Vector3(x, 0f, z), blanc);
            Troncon(cloture, new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), blanc);
            Troncon(cloture, new Vector3(x, 0f, -z), new Vector3(x, 0f, z), blanc);
            Vector3 a = new Vector3(-x, 0f, -z), b = new Vector3(x, 0f, -z), milieu = (a + b) / 2f;
            Vector3 demi = Vector3.right * (LargeurPortail / 2f);
            Troncon(cloture, a, milieu - demi, blanc);
            Troncon(cloture, milieu + demi, b, blanc);
            var bois = MateriauExistant("BoisSombre", new Color(0.33f, 0.21f, 0.12f));
            foreach (var poteau in new[] { milieu - demi, milieu + demi })
                Bloc(PrimitiveType.Cube, "PoteauBarriere", cloture, poteau + Vector3.up * 1.1f, new Vector3(0.25f, 2.2f, 0.25f), bois);
            AjouterBarriereOuverture(cloture, milieu + demi, b - a);
        }

        // ───── La ferme de Stanley dans la carte ouverte (2026-11-17, Benjamin : « mets les barrières chez Stanley dans les deux maps » ;
        // « dans la carte principale, le joueur spawn chez Stanley, un dialogue se lance, Stanley lui donne le terrain d'en face ») ─────
        public const string NomDepartChezStanley = "DepartChezStanley";

        // Remet la clôture blanche et son portail (« ClotureFerme », disparue des scènes) autour de la cour, calée sur la maison de Stanley
        // telle qu'elle est posée ; pose le repère d'arrivée de John devant Stanley ; relie Stanley à la première étape de la suite du
        // tutoriel (il y parle). Ne refait rien de ce qui existe. Puis Ctrl+S ; le tutoriel (copie de la carte) : « Construire le tutoriel ».
        [OutilRanch("Ranch/Carte/Ferme de Stanley : clôture, portail et arrivée de John (carte ouverte)")]
        static void FermeDeStanleyDansLaCarte()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Ranch : quitte le Play d'abord."); return; }
            var maison = TrouverDansScene(t => t.name == "MaisonStanley");
            if (!maison) { Debug.LogError("Ranch : pas de « MaisonStanley » dans la scène ouverte : rien n'est posé."); return; }
            // La ferme est posée autour de la maison (même plan que ConstruireFermeStanley).
            Vector3 centre = maison.position - MaisonDansFerme;
            var faits = new System.Collections.Generic.List<string>();

            if (!TrouverDansScene(t => t.name == "ClotureFerme"))
            {
                ConstruireClotureFerme(AuSol(centre));
                var cloture = TrouverDansScene(t => t.name == "ClotureFerme");
                if (cloture) Undo.RegisterCreatedObjectUndo(cloture.gameObject, "Clôture de la ferme de Stanley");
                faits.Add("clôture blanche et portail (au sud, face à la route)");
            }
            else faits.Add("clôture déjà là");

            // Les piquets disent qu'un terrain est à vendre (Benjamin, 2026-11-17) : la ferme clôturée n'en a plus. Ceux de sa ZoneRanch
            // (la limite de la propriété, autour de la cour) sont désactivés (Ctrl+Z les remet).
            int caches = 0;
            foreach (var zone in Object.FindObjectsByType<ZoneRanch>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (DistanceAPlatEditeur(zone.transform.position, centre) > 20f) continue;
                foreach (var t in zone.GetComponentsInChildren<Transform>(true))
                    if (t.name == "Piquet" && t.gameObject.activeSelf)
                    {
                        Undo.RecordObject(t.gameObject, "Piquets de la ferme de Stanley");
                        t.gameObject.SetActive(false);
                        caches++;
                    }
            }
            if (caches > 0) faits.Add($"{caches} piquet(s) de la ferme cachés (terrain clôturé)");

            var stanley = TrouverDansScene(t => t.name == "Stanley" && t.GetComponentInParent<Rigidbody>() == null)
                          ?? TrouverDansScene(t => t.name == "PnjStanley");
            var depart = TrouverDansScene(t => t.name == NomDepartChezStanley);
            if (!depart)
            {
                // Devant Stanley (4 m vers la route), tourné vers lui.
                Vector3 devantStanley = stanley ? stanley.position : centre + StanleyDansFerme;
                var p = new GameObject(NomDepartChezStanley).transform;
                p.position = AuSol(devantStanley + Vector3.back * 4f);
                p.rotation = Quaternion.LookRotation(Horizontal(devantStanley - p.position));
                Undo.RegisterCreatedObjectUndo(p.gameObject, "Arrivée de John chez Stanley");
                faits.Add($"repère « {NomDepartChezStanley} » (déplaçable)");
            }

            var etape = Object.FindAnyObjectByType<EtapeTerrain>(FindObjectsInactive.Include);
            if (etape && stanley)
            {
                Lier(etape, "stanley", stanley);
                faits.Add("Stanley relié à l'étape du terrain (il y parle)");
            }
            else if (!stanley) faits.Add("PAS de Stanley trouvé dans la scène (l'étape du terrain se fera sans dialogue)");
            EditorSceneManagerMarquer();
            Debug.Log($"Ranch : ferme de Stanley : {string.Join(" ; ", faits)}. Enregistre la scène (Ctrl+S) ; pour le tutoriel : « Construire le tutoriel ».");
        }

        // ───── Le dialogue de Stanley qui donne le terrain (2026-11-17, Benjamin : « tu peux créer un dialogue ? » ; « change le système
        // de dialogue du tuto avec celui actuel » : d'abord celui-ci) ─────
        const string CheminDialogueStanley = "Assets/_Sandbox/VieDesPnj/Dialogues/Graphes/StanleyTonTerrain.asset";
        const string CheminProjetDialogues = "Assets/_Sandbox/VieDesPnj/Dialogues/Dialogues.yarnproject";

        // Crée le dialogue (s'il n'existe pas : tes textes ne sont jamais écrasés) et le pose sur Stanley dans la carte ouverte (DialoguePnj).
        // Il s'ouvre dans « Ranch > Dialogues » par le champ du dialogue, en haut (Stanley n'a pas de fiche de personnage).
        [OutilRanch("Ranch/Carte/Dialogue de Stanley : il donne Ton terrain (carte ouverte)")]
        static void DialogueDeStanley()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Ranch : quitte le Play d'abord."); return; }
            var graphe = AssetDatabase.LoadAssetAtPath<GrapheDialogue>(CheminDialogueStanley);
            bool cree = false;
            if (!graphe)
            {
                graphe = NouveauDialogueStanley();
                AssetDatabase.CreateAsset(graphe, CheminDialogueStanley);
                cree = true;
            }
            else RetirerLaConditionTerrainDonne(graphe);
            var projet = AssetDatabase.LoadAssetAtPath<Yarn.Unity.YarnProject>(CheminProjetDialogues);
            if (projet && graphe.projet != projet) { graphe.projet = projet; EditorUtility.SetDirty(graphe); }
            AssetDatabase.SaveAssets();
            ExportYarn.Ecrire(graphe);

            var stanley = TrouverDansScene(t => t.name == "Stanley" && t.GetComponentInParent<Rigidbody>() == null);
            if (!stanley)
            {
                Debug.LogError($"Ranch : dialogue de Stanley {(cree ? "créé" : "déjà là")} ({CheminDialogueStanley}), mais pas de « Stanley » dans la scène ouverte.");
                return;
            }
            var d = stanley.GetComponent<DialoguePnj>();
            if (!d) d = Undo.AddComponent<DialoguePnj>(stanley.gameObject);
            if (projet) Lier(d, "projet", projet);
            Regler(d, "noeud", p => p.stringValue = graphe.Titre);
            var etape = Object.FindAnyObjectByType<EtapeTerrain>(FindObjectsInactive.Include);
            if (etape) Lier(etape, "stanley", stanley);
            EditorSceneManagerMarquer();
            Selection.activeObject = graphe;
            Debug.Log($"Ranch : dialogue de Stanley {(cree ? "CRÉÉ" : "déjà là (gardé tel quel)")} : {CheminDialogueStanley} (nœud « {graphe.Titre} »), posé sur Stanley. " +
                      "Pour le réécrire : Ranch > Dialogues, champ du dialogue en haut. Enregistre la scène (Ctrl+S).");
        }

        // La première version avait une carte Si… « Ton terrain est déjà au joueur » (2026-11-17, Benjamin : « non, il n'y a pas de si :
        // c'est Stanley qui lui donne ») : retirée avec sa branche, le Début va droit à la première réplique.
        static void RetirerLaConditionTerrainDonne(GrapheDialogue g)
        {
            var si = g.cartes.Find(c => c.type == GrapheDialogue.TypeCarte.Si && c.lignes.Exists(l => l.fonction == "terrain_donne"));
            if (si == null) return;
            Undo.RecordObject(g, "Retirer la condition du terrain");
            var debut = g.Debut;
            if (debut.suivante == si.id) debut.suivante = si.sinon;
            var branche = g.Trouver(si.suivante);
            if (branche != null)
            {
                var fin = g.Trouver(branche.suivante);
                if (fin != null && fin.type == GrapheDialogue.TypeCarte.Fin) g.cartes.Remove(fin);
                g.cartes.Remove(branche);
            }
            g.cartes.Remove(si);
            EditorUtility.SetDirty(g);
            Debug.Log("Ranch : dialogue de Stanley : la carte Si… (terrain déjà donné) et sa branche sont retirées ; le Début mène à « Te voilà, fiston ».");
        }

        // Le dialogue de départ (prototype) : Stanley parle, John répond (choix), Faire… « Donner Ton terrain », la dernière réplique, Fin.
        static GrapheDialogue NouveauDialogueStanley()
        {
            var g = ScriptableObject.CreateInstance<GrapheDialogue>();
            g.titre = "StanleyTonTerrain";
            var debut = g.Debut;
            debut.position = new Vector2(40f, 260f);
            GrapheDialogue.Carte Replique(string texte, float x, float y)
            {
                var c = g.Ajouter(GrapheDialogue.TypeCarte.Replique, new Vector2(x, y));
                c.texte = texte;
                return c;
            }
            var r1 = Replique("Te voilà, fiston. Ils ne t'ont pas trop secoué, les Hill ?", 300f, 260f);
            debut.suivante = r1.id;
            var r2 = Replique("Écoute-moi. Le terrain d'en face, de l'autre côté du chemin : il est à toi.", 820f, 300f);
            r1.choix.Add(new GrapheDialogue.Choix { texte = "Ça va, papa. Ils voulaient juste me faire peur.", suivante = r2.id });
            var r3 = Replique("Ce n'est pas grand-chose. Une petite maison, de quoi élever quelques poules. Mais c'est un début.", 1120f, 300f);
            r2.suivante = r3.id;
            var faire = g.Ajouter(GrapheDialogue.TypeCarte.Faire, new Vector2(1420f, 300f));
            faire.lignes.Add(new GrapheDialogue.Ligne { fonction = "donner_terrain" });
            r3.choix.Add(new GrapheDialogue.Choix { texte = "Merci, papa. Je vais en faire quelque chose.", suivante = faire.id });
            var r4 = Replique("Va voir ta maison. Il y a un ordinateur pour gérer tout ça.", 1700f, 300f);
            faire.suivante = r4.id;
            var fin2 = g.Ajouter(GrapheDialogue.TypeCarte.Fin, new Vector2(2000f, 300f));
            r4.suivante = fin2.id;
            return g;
        }

        // Retire le PC (poste de gestion) d'une maison : son objet, ou le composant s'il est sur la racine.
        static int RetirerPC(Transform racine)
        {
            int n = 0;
            foreach (var poste in racine.GetComponentsInChildren<PosteDeGestion>(true))
            {
                if (!poste) continue;
                if (poste.gameObject == racine.gameObject) Object.DestroyImmediate(poste, true);
                else Object.DestroyImmediate(poste.gameObject, true);
                n++;
            }
            return n;
        }

        // Stanley n'a pas de PC et sa ferme n'est pas au joueur (2026-11-17, Benjamin) : le PC sort du prefab MaisonStanley (copie d'avant
        // dans Sauvegardes/), la ZoneRanch de sa ferme est supprimée de la carte ouverte, et les « Zone de ton terrain » en double (une
        // par passage d'un ancien outil) aussi : seule reste celle reliée au PC de Ton terrain. Ctrl+Z pour la scène.
        [OutilRanch("Ranch/Carte/Ferme de Stanley : retirer son PC et sa propriété (carte ouverte)")]
        static void RetirerPCDeStanley()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("Ranch : quitte le Play d'abord."); return; }
            var faits = new System.Collections.Generic.List<string>();

            // 1. le prefab de la maison
            var prefab = TrouverPrefab("MaisonStanley");
            string chemin = prefab ? AssetDatabase.GetAssetPath(prefab) : null;
            if (!string.IsNullOrEmpty(chemin))
            {
                var contenu = PrefabUtility.LoadPrefabContents(chemin);
                bool aUnPC = contenu.GetComponentInChildren<PosteDeGestion>(true);
                if (aUnPC)
                {
                    System.IO.Directory.CreateDirectory("Sauvegardes");
                    System.IO.File.Copy(chemin, "Sauvegardes/MaisonStanley-avant-retrait-PC.prefab", true);
                    int n = RetirerPC(contenu.transform);
                    PrefabUtility.SaveAsPrefabAsset(contenu, chemin);
                    faits.Add($"PC retiré du prefab MaisonStanley ({n}) ; copie d'avant : Sauvegardes/MaisonStanley-avant-retrait-PC.prefab");
                }
                else faits.Add("le prefab MaisonStanley n'a déjà plus de PC");
                PrefabUtility.UnloadPrefabContents(contenu);
            }
            else faits.Add("PAS de prefab MaisonStanley trouvé");

            // 2. la propriété de la ferme (sa ZoneRanch, autour de la maison)
            var maison = TrouverDansScene(t => t.name == "MaisonStanley");
            Vector3 centre = maison ? maison.position - MaisonDansFerme : FermeStanleyCarte.Centre;
            var postes = Object.FindObjectsByType<PosteDeGestion>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var reliees = new System.Collections.Generic.HashSet<Object>();
            foreach (var p in postes)
            {
                var z = new SerializedObject(p).FindProperty("zone").objectReferenceValue;
                if (z) reliees.Add(z);
            }
            int fermes = 0, doubles = 0;
            var toutes = Object.FindObjectsByType<ZoneRanch>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            // aucune « Zone de ton terrain » reliée à un PC (lien perdu) : la première est gardée, jamais toutes supprimées
            ZoneRanch gardee = System.Array.Find(toutes, z => z && z.name == "Zone de ton terrain" && reliees.Contains(z))
                               ?? System.Array.Find(toutes, z => z && z.name == "Zone de ton terrain");
            foreach (var zone in toutes)
            {
                if (!zone) continue;
                bool deStanley = DistanceAPlatEditeur(zone.transform.position, centre) < 20f;
                bool enDouble = !deStanley && zone.name == "Zone de ton terrain" && zone != gardee && !reliees.Contains(zone);
                if (!deStanley && !enDouble) continue;
                Undo.DestroyObjectImmediate(zone.gameObject);
                if (deStanley) fermes++; else doubles++;
            }
            faits.Add(fermes > 0 ? "propriété de la ferme de Stanley supprimée" : "pas de propriété sur la ferme de Stanley");
            if (doubles > 0) faits.Add($"{doubles} « Zone de ton terrain » en double supprimée(s) (reste celle du PC de Ton terrain)");
            EditorSceneManagerMarquer();
            Debug.Log($"Ranch : ferme de Stanley : {string.Join(" ; ", faits)}. Enregistre la scène (Ctrl+S), puis « Construire le tutoriel ».");
        }

        static void EditorSceneManagerMarquer() =>
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene());

        // Les champs de Stanley (ChampsStanleyCarte), juste au nord de sa cour, en décor (plan de Benjamin, 2026-10-16) : un
        // enclos de clôture blanche avec deux entrées au sud (les chemins de PistesCarte y arrivent), un champ labouré à
        // l'ouest (des sillons du nord au sud), une cour de terre à l'est avec la grange rouge, un silo et une remise.
        static void ConstruireChampsStanley(Transform parent)
        {
            var lieu = ChampsStanleyCarte;
            var champs = Vide(lieu.nom, parent, Vector3.zero);
            champs.position = lieu.Centre;
            float x = lieu.Taille.x / 2f - 1f, z = lieu.Taille.y / 2f - 1f;
            var blanc = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));
            // Les entrées (des trous de 5 m au sud), en face des chemins : plan x 366 et 414.
            float entreeOuest = 366f - lieu.CentrePlan.x, entreeEst = 414f - lieu.CentrePlan.x;
            Troncon(champs, new Vector3(-x, 0f, z), new Vector3(x, 0f, z), blanc);
            Troncon(champs, new Vector3(-x, 0f, -z), new Vector3(-x, 0f, z), blanc);
            Troncon(champs, new Vector3(x, 0f, -z), new Vector3(x, 0f, z), blanc);
            Troncon(champs, new Vector3(-x, 0f, -z), new Vector3(entreeOuest - 2.5f, 0f, -z), blanc);
            Troncon(champs, new Vector3(entreeOuest + 2.5f, 0f, -z), new Vector3(entreeEst - 2.5f, 0f, -z), blanc);
            Troncon(champs, new Vector3(entreeEst + 2.5f, 0f, -z), new Vector3(x, 0f, -z), blanc);

            // Le champ : de la terre labourée et ses sillons, à l'ouest.
            var terre = MateriauExistant("TerreLabouree", new Color(0.4f, 0.29f, 0.19f));
            var sillon = MateriauExistant("SillonChamp", new Color(0.3f, 0.21f, 0.13f));
            float champOuest = -x + 3f, champEst = 9f, champSud = -z + 4f, champNord = z - 3f;
            Bloc(PrimitiveType.Cube, "Champ", champs, new Vector3((champOuest + champEst) / 2f, 0.03f, (champSud + champNord) / 2f),
                new Vector3(champEst - champOuest, 0.06f, champNord - champSud), terre, false);
            for (float sx = champOuest + 1f; sx < champEst - 0.5f; sx += 2f)
                Bloc(PrimitiveType.Cube, "Sillon", champs, new Vector3(sx, 0.1f, (champSud + champNord) / 2f),
                    new Vector3(0.7f, 0.14f, champNord - champSud - 1f), sillon, false);

            // La cour de terre battue à l'est, la grange (porte vers le sud), le silo, la remise.
            var cour = MateriauExistant("TerreBattue", new Color(0.55f, 0.45f, 0.33f));
            Bloc(PrimitiveType.Cube, "Cour", champs, new Vector3((champEst + 2f + x) / 2f, 0.025f, 0f), new Vector3(x - champEst - 2f, 0.05f, 2f * z), cour, false);
            Vector3 Point(float lx, float lz) => champs.TransformPoint(new Vector3(lx, 0f, lz));
            var sud = Quaternion.Euler(0f, 180f, 0f);
            InstancierPrefab("GrangeRouge", ConstruireModeleGrangeRouge, Point(24f, 10f), sud, DossierFerme).SetParent(champs, true);
            InstancierPrefab("SiloFerme", ConstruireModeleSiloFerme, Point(13.5f, 18f), Quaternion.identity, DossierFerme).SetParent(champs, true);
            InstancierPrefab("Remise", ConstruireModeleRemise, Point(25f, -14f), sud, DossierFerme).SetParent(champs, true);
        }

        // Un silo à grain de ferme : une tour de tôle de 4 m de diamètre et 11 m de haut, son toit en dôme.
        static Transform ConstruireModeleSiloFerme()
        {
            var racine = new GameObject("SiloFerme").transform;
            var tole = MatGrisMetal;
            Bloc(PrimitiveType.Cylinder, "Tour", racine, new Vector3(0f, 5.5f, 0f), new Vector3(4f, 5.5f, 4f), tole);
            Bloc(PrimitiveType.Sphere, "Dome", racine, new Vector3(0f, 11f, 0f), new Vector3(4f, 2f, 4f), tole, false);
            return racine;
        }

        // Une remise en bois (8 × 6 m), la porte vers +Z.
        static Transform ConstruireModeleRemise() => ConstruireModeleMaisonSimple("Remise", new Vector3(8f, 3.2f, 6f),
            MateriauExistant("BoisDelave", new Color(0.55f, 0.52f, 0.47f)), MateriauExistant("ToitGrangeSombre", new Color(0.25f, 0.22f, 0.2f)), 25f);

        // Le petit poulailler (prefab PoulaillerPetit : enclos, cabane, nids, mangeoire, abreuvoir, coffre) et ses
        // poules. Les prefabs manquants sont d'abord créés (Ranch > Créer les prefabs des poules et poulaillers).
        static void ConstruirePoulaillerStanley(ReglagesRanch reglages, Vector3 position)
        {
            if (!TrouverPrefab(Poulaillers[0].nom) || !TrouverPrefab("Poule")) CreerPrefabsPoules();
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(TrouverPrefab(Poulaillers[0].nom));
            instance.transform.SetPositionAndRotation(position, Quaternion.identity);
            var poulailler = instance.GetComponent<Poulailler>();

            var modelePoule = ConstruirePrefabPoule(reglages);
            // Pas plus de poules que le poulailler n'en accueille (« Max Poules » sur son prefab) : une poule en trop
            // resterait dehors, sans manger ni boire.
            int nombre = poulailler ? Mathf.Min(PoulesStanley.Length, poulailler.MaxPoules) : PoulesStanley.Length;
            for (int i = 0; i < nombre; i++)
            {
                var place = PoulesStanley[i];
                var poule = (GameObject)PrefabUtility.InstantiatePrefab(modelePoule.gameObject);
                poule.transform.SetPositionAndRotation(instance.transform.TransformPoint(place), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
                if (poulailler) Lier(poule.GetComponent<Poule>(), "poulailler", poulailler);
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ranch.Editeur
{
    using Arbre = ForetDesCollinesDonnees.Arbre;

    // LA FORÊT DES COLLINES SUR LA CARTE (2026-12-08, Docs/Exterieur.md « Forêt des collines ») : Benjamin, après l'essai : « ça me plaît, mais plus
    // réparti, il en faudrait beaucoup plus, sinon les montagnes seront nues » ; « fais-le sur la carte principale et je vois comment ça rend ».
    // « Poser » (carte principale ouverte), en une fois :
    //  0. copie du terrain (Genere/Carte/Relief.asset) et des scènes qui l'utilisent dans Sauvegardes/ForetCollines_<date>/ ;
    //  1. les sapins des collines (à plus de ForetCollines.MargeHorsZone m hors de la zone jouable) sont relevés, et d'AUTRES sont plantés dans les
    //     collines (PlanterForetCollines : les règles du peuplement, plus serré, plus haut, jusqu'au bord du terrain) ;
    //  2. les données de la forêt (ForetCollines.ConstruireDonnees) : les sapins du pied dessinés en série, la canopée au-delà ;
    //  3. les sapins des collines quittent le terrain (relevé dans sapins-retires.json) ;
    //  4. dans CHAQUE scène qui utilise ce terrain (carte principale, tutoriel, carte de debug…) : l'objet « Forêt des collines » (ForetDesCollines)
    //     et les capsules des troncs retirés coupées ; les scènes sont enregistrées.
    // Rejouable : la pose d'avant est d'abord défaite dans le terrain (ses sapins remis), puis tout est refait.
    // « Remettre » : les sapins retirés reviennent dans le terrain, les capsules sont rallumées, l'objet est retiré des scènes.
    public static partial class ConstructeurScene
    {
        const string CheminDonneesForet = DossierCarte + "/ForetCollines.asset";
        const string NomForetCollines = "Forêt des collines";
        const string FichierDernierForet = "Sauvegardes/ForetCollines-dernier.txt";
        const string RacineCollisionsArbres = "Arbres du terrain (collisions)";

        // Les sapins plantés en plus dans les collines (réglages ; les autres règles sont celles du peuplement, PeuplementArbres.cs) :
        const float DensiteForetCollines = 200f;            // arbres par hectare au cœur (comme le peuplement : un candidat par case de 7,1 m)
        const float CouvertureForetCollines = 0.85f;        // part du sol libre en forêt (le peuplement des montagnes : 0,65, et plafonné)
        const float FonduBordForet = 40f;                   // la forêt s'éclaircit sur les derniers mètres avant le bord du terrain
        const float AltitudeForetCollines = 230f, AltitudeLimiteForet = 290f;   // forêt pleine jusqu'à, plus aucun arbre au-dessus (le peuplement : 150 / 165)
        const float PenteLibreForet = 0.5f, PenteMaxForet = 1.0f;               // pleine jusqu'à 50 %, plus rien à 100 % (45°)
        const float PenteRocheForet = 0.8f, RocheMaxForet = 0.6f;               // la roche nue : seulement sur pente forte ET roche franche

        [Serializable] class SapinRetire
        {
            public Vector3 position;        // dans le terrain (0..1)
            public float largeur, hauteur, rotation;
            public int sorte;
            public Color32 couleur, couleurLumiere;
        }
        [Serializable] class ReleveForet { public string terrain; public List<SapinRetire> sapins = new List<SapinRetire>(); }

        [OutilRanch("Ranch/Carte/Forêt des collines : poser (sapins des collines en série, canopée, plus d'arbres)")]
        static void MenuPoserForetCollines()
        {
            if (ArreterLePlayPuis(MenuPoserForetCollines)) return;      // en Play : le Play s'arrête, puis la pose se fait
            if (RefuserSiArbresZoneEnSerie("Forêt des collines")) return;   // (l'écart entre troncs se mesure aux arbres du terrain)
            var terrain = TerrainJeu.Principal;
            string cheminRelief = DossierCarte + "/Relief.asset";
            if (!terrain || !terrain.terrainData || AssetDatabase.GetAssetPath(terrain.terrainData) != cheminRelief)
            {
                EditorUtility.DisplayDialog("Forêt des collines", "Ouvre la carte principale (le terrain « Relief ») d'abord.", "OK");
                return;
            }
            var scenes = ScenesDuTerrain(cheminRelief);
            if (!EditorUtility.DisplayDialog("Forêt des collines",
                    "Les sapins des collines (hors de la zone de jeu) quittent le terrain ; d'autres sont plantés dans les collines ; la forêt (sapins en série au pied, " +
                    $"canopée au-delà de {ForetCollines.DebutCanopee:0} m) est posée dans les scènes qui utilisent ce terrain :\n\n" +
                    string.Join("\n", scenes.Select(Path.GetFileNameWithoutExtension)) +
                    "\n\nCopie du terrain et de ces scènes avant, dans Sauvegardes/. « Forêt des collines : remettre » défait tout. Les scènes sont enregistrées.",
                    "Poser la forêt", "Annuler")) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var principale = SceneManager.GetActiveScene();
            var donnees = terrain.terrainData;
            Vector3 origine = terrain.transform.position;

            try
            {
                // 0. la pose d'avant, défaite dans le terrain (ses sapins remis) ; puis la copie
                EditorUtility.DisplayProgressBar("Forêt des collines", "Copie du terrain et des scènes", 0.02f);
                int remis = RemettreSapinsDansTerrain(donnees, LireReleveForet(out _));
                string dossier = $"Sauvegardes/ForetCollines_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}";
                Directory.CreateDirectory(dossier);
                AssetDatabase.SaveAssets();
                File.Copy(cheminRelief, Path.Combine(dossier, "Relief.asset"), true);
                foreach (var s in scenes) File.Copy(s, Path.Combine(dossier, Path.GetFileName(s)), true);

                // 1. les sapins des collines, et ceux qu'on plante en plus
                EditorUtility.DisplayProgressBar("Forêt des collines", "Les sapins des collines, et ceux qu'on plante", 0.1f);
                var instances = donnees.treeInstances;
                var arbres = instances.Select(a => ForetCollines.DuTerrain(donnees, origine, a)).ToArray();
                var dansCollines = arbres.Select(a => ForetCollines.HorsZone(a) > ForetCollines.MargeHorsZone).ToArray();
                var collines = arbres.Where((a, i) => dansCollines[i]).ToList();
                var plantes = PlanterForetCollines(terrain, principale, arbres, out string bilanPlantes);

                // 2. les données de la forêt
                EditorUtility.DisplayProgressBar("Forêt des collines", "La forêt : sapins du pied et canopée", 0.4f);
                float Sol(float x, float z) => terrain.SampleHeight(new Vector3(x, 0f, z)) + origine.y;
                var foret = ForetCollines.ConstruireDonnees(collines.Concat(plantes).ToList(), donnees.treePrototypes, Sol, CheminDonneesForet,
                    $"{collines.Count} du terrain + {plantes.Count} plantés", out string bilanForet);

                // 3. le terrain sans les sapins des collines (relevé d'abord : « remettre » les rend)
                EditorUtility.DisplayProgressBar("Forêt des collines", "Le terrain", 0.75f);
                var releve = new ReleveForet { terrain = cheminRelief };
                var gardes = new List<TreeInstance>();
                for (int i = 0; i < instances.Length; i++)
                {
                    if (!dansCollines[i]) { gardes.Add(instances[i]); continue; }
                    var a = instances[i];
                    releve.sapins.Add(new SapinRetire
                    {
                        position = a.position, largeur = a.widthScale, hauteur = a.heightScale, rotation = a.rotation, sorte = a.prototypeIndex,
                        couleur = a.color, couleurLumiere = a.lightmapColor,
                    });
                }
                File.WriteAllText(Path.Combine(dossier, "sapins-retires.json"), JsonUtility.ToJson(releve));
                File.WriteAllText(FichierDernierForet, dossier);
                donnees.SetTreeInstances(gardes.ToArray(), false);
                terrain.Flush();
                EditorUtility.SetDirty(donnees);
                AssetDatabase.SaveAssets();

                // 4. chaque scène du terrain : la forêt posée, les capsules des troncs retirés coupées
                var retires = new PiedsRetires(collines);
                var bilansScenes = new List<string>();
                for (int k = 0; k < scenes.Count; k++)
                {
                    EditorUtility.DisplayProgressBar("Forêt des collines", $"Scène {Path.GetFileNameWithoutExtension(scenes[k])}", 0.8f + 0.18f * k / scenes.Count);
                    bilansScenes.Add(DansChaqueScene(scenes[k], sc => PoserForetDansScene(sc, foret, retires)));
                }
                EditorSceneManager.SetActiveScene(principale);

                string bilan = $"Forêt des collines posée ({DateTime.Now:yyyy-MM-dd HH:mm:ss}).\n  {bilanPlantes}\n  {bilanForet}\n" +
                               $"  Terrain : {releve.sapins.Count} sapins des collines retirés (relevé dans {dossier}/sapins-retires.json), {gardes.Count} gardés" +
                               (remis > 0 ? $" ; {remis} remis d'abord (pose d'avant défaite)" : "") + ".\n" +
                               $"  Scènes : {string.Join(" ; ", bilansScenes)}\n  Copie d'avant : {dossier}/ (Relief.asset et les scènes).";
                Debug.Log(bilan);
                Directory.CreateDirectory("Logs/Tests");
                File.WriteAllText("Logs/Tests/foret_collines_carte.txt", bilan + "\n", System.Text.Encoding.UTF8);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        [OutilRanch("Ranch/Carte/Forêt des collines : remettre (les sapins des collines dans le terrain)")]
        static void MenuRemettreForetCollines()
        {
            if (ArreterLePlayPuis(MenuRemettreForetCollines)) return;
            var releve = LireReleveForet(out string dossier);
            if (releve == null) { EditorUtility.DisplayDialog("Forêt des collines", "Rien à remettre : la forêt des collines n'est pas posée.", "OK"); return; }
            var donnees = AssetDatabase.LoadAssetAtPath<TerrainData>(releve.terrain);
            if (!donnees) { Debug.LogError($"Forêt des collines : terrain {releve.terrain} introuvable."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var active = SceneManager.GetActiveScene();
            try
            {
                EditorUtility.DisplayProgressBar("Forêt des collines", "Le terrain", 0.1f);
                int remis = RemettreSapinsDansTerrain(donnees, releve);
                AssetDatabase.SaveAssets();
                var origine = new Vector3(-TailleRelief / 2f, -ProfondeurSousVallee, -TailleRelief / 2f);
                var retires = new PiedsRetires(releve.sapins.Select(s => new Arbre { pied = origine + Vector3.Scale(s.position, donnees.size) }));
                var bilans = new List<string>();
                var scenes = ScenesDuTerrain(releve.terrain);
                for (int k = 0; k < scenes.Count; k++)
                {
                    EditorUtility.DisplayProgressBar("Forêt des collines", $"Scène {Path.GetFileNameWithoutExtension(scenes[k])}", 0.3f + 0.65f * k / scenes.Count);
                    bilans.Add(DansChaqueScene(scenes[k], sc => RetirerForetDeScene(sc, retires)));
                }
                if (active.IsValid() && active.isLoaded) EditorSceneManager.SetActiveScene(active);
                File.Delete(FichierDernierForet);
                Debug.Log($"Forêt des collines remise : {remis} sapins rendus au terrain ; {string.Join(" ; ", bilans)}. (Copie d'avant la pose : {dossier}/.)");
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
        }

        // ───── Planter plus de sapins dans les collines ─────

        // Les sapins à planter dans les collines, en plus de ceux du terrain (« existants » : TOUS les arbres du terrain, pour l'écart entre troncs).
        // Le même masque de bois que le peuplement (BruitPeuplement), la même gêne (voies, fleuve, prés, lieux, étangs), les mêmes modèles ;
        // plus serré (CouvertureForetCollines), plus haut (AltitudeLimiteForet), sur des pentes plus fortes, sans plafond, jusqu'au bord du terrain.
        // Un hasard tiré de la position : le même résultat à chaque pose.
        internal static List<Arbre> PlanterForetCollines(Terrain terrain, Scene scene, IList<Arbre> existants, out string bilan)
        {
            var sol = new SolArbres(terrain);
            var origine = terrain.transform.position;
            var (routes, chemins, fleuve, pres) = TracesPourArbres();
            var place = new GrilleDisques();
            foreach (var a in existants) place.Ajouter(a.pied.x, a.pied.z, EcartMinArbre * 0.5f * Mathf.Clamp(a.hauteur, 0.5f, 2f));
            int rochers = AjouterRochers(scene, place);

            // les modèles du peuplement → les sortes du terrain (prefab « <modèle>_Terrain »), et leur échelle de prefab
            var protos = terrain.terrainData.treePrototypes;
            var sorteDe = new int[SapinsPeuplement.Length];
            var echelleDe = new float[SapinsPeuplement.Length];
            for (int m = 0; m < SapinsPeuplement.Length; m++)
            {
                sorteDe[m] = Array.FindIndex(protos, p => p.prefab && p.prefab.name == SapinsPeuplement[m] + "_Terrain");
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(DossierSapins + SapinsPeuplement[m] + ".prefab");
                echelleDe[m] = source ? source.transform.localScale.y : 1f;
            }
            int secours = Array.Find(sorteDe, s => s >= 0);
            if (sorteDe.All(s => s < 0)) { bilan = "plantés : aucun (pas de sapin du peuplement dans les arbres du terrain)"; return new List<Arbre>(); }
            for (int m = 0; m < sorteDe.Length; m++) if (sorteDe[m] < 0) sorteDe[m] = secours;

            float cote = Mathf.Sqrt(10000f / DensiteForetCollines), aireCase = cote * cote / 10000f;
            var candidats = new List<(int ci, int cj, float x, float z, float gene, float voulue, float altitude, float bruit)>();
            var bruits = new List<float>();
            float surface = 0f;
            int nCases = Mathf.FloorToInt((sol.taille - 4f) / cote);
            for (int cj = 0; cj < nCases; cj++)
                for (int ci = 0; ci < nCases; ci++)
                {
                    float x = origine.x + 2f + (ci + HasardArbre(ci, cj, 41)) * cote, z = origine.z + 2f + (cj + HasardArbre(ci, cj, 42)) * cote;
                    if (HorsZoneFinale(x, z) <= ForetCollines.MargeHorsZone) continue;
                    if (PartDesert(x, z) > PartDesertArbres) continue;   // (2026-12-08) jamais côté désert
                    float bord = Lisse(sol.DistanceAuBord(x, z) / FonduBordForet);
                    if (bord <= 0f) continue;
                    surface += aireCase;
                    float gene = GeneArbre(x, z, routes, chemins, fleuve, pres);
                    if (gene <= 0f) continue;
                    float aptitude = AptitudeForet(sol, x, z, out float altitude);
                    if (aptitude <= 0f) continue;
                    float bruit = BruitPeuplement(x, z);
                    bruits.Add(bruit);
                    float voulue = Mathf.Clamp(CouvertureForetCollines * aptitude * bord, 0f, 0.95f);
                    if (voulue > 0f) candidats.Add((ci, cj, x, z, gene, voulue, altitude, bruit));
                }
            bruits.Sort();
            float Seuil(float couverture) => bruits.Count == 0 ? 1f : bruits[Mathf.Clamp(Mathf.RoundToInt((1f - couverture) * (bruits.Count - 1)), 0, bruits.Count - 1)];

            var plantes = new List<Arbre>();
            int pasLaPlace = 0;
            foreach (var (ci, cj, x, z, gene, voulue, altitude, bruit) in candidats)
            {
                float seuil = Seuil(voulue);
                float chance = Lisse((bruit - seuil) / LargeurLisiere + 0.5f) * gene;
                if (HasardArbre(ci, cj, 43) >= chance) continue;
                // au cœur : les grands « Dense » ; en lisière : « Ouvert » ou « Petit » ; en haut : « Petit »
                bool epars = altitude > AltitudeForetCollines, coeur = !epars && bruit - seuil > LargeurLisiere;
                float tirage = HasardArbre(ci, cj, 44), echelle;
                int modele;
                if (coeur)
                {
                    modele = tirage < PartDenseAuCoeur ? DenseGrand : OuvertGrand;
                    echelle = Mathf.Lerp(EchelleCoeurMin, EchelleCoeurMax, HasardArbre(ci, cj, 45));
                }
                else
                {
                    modele = epars ? (tirage < 0.5f ? DensePetit : OuvertPetit) : tirage < 0.4f ? OuvertGrand : tirage < 0.7f ? OuvertPetit : DensePetit;
                    echelle = Mathf.Lerp(EchelleLisiereMin, EchelleLisiereMax, HasardArbre(ci, cj, 45));
                }
                if (!place.Libre(x, z, EcartMinArbre * 0.5f * echelle)) { pasLaPlace++; continue; }
                place.Ajouter(x, z, EcartMinArbre * 0.5f * echelle);
                float s = echelleDe[modele] * echelle;
                plantes.Add(new Arbre
                {
                    pied = new Vector3(x, sol.Hauteur(x, z) - EnfoncementArbre, z), rotation = HasardArbre(ci, cj, 46) * Mathf.PI * 2f,
                    largeur = s, hauteur = s, sorte = sorteDe[modele],
                });
            }
            bilan = $"plantés : {plantes.Count} sapins de plus dans les collines ({surface:0} ha hors de la zone jouable, {candidats.Count} places possibles, " +
                    $"{pasLaPlace} trop près d'un tronc ou d'un rocher ; {rochers} rochers évités ; couverture visée {CouvertureForetCollines:0.00}, " +
                    $"forêt jusqu'à {AltitudeForetCollines:0} m, plus rien au-dessus de {AltitudeLimiteForet:0} m)";
            return plantes;
        }

        // La note d'aptitude du sol pour la forêt des collines (0 : pas d'arbre) : celle du peuplement, en plus permissive.
        static float AptitudeForet(SolArbres sol, float x, float z, out float altitude)
        {
            altitude = sol.Hauteur(x, z);
            if (altitude > AltitudeLimiteForet) return 0f;
            Vector2 g = sol.Gradient(x, z);
            float pente = g.magnitude;
            float fPente = pente <= PenteLibreForet ? 1f : Mathf.Lerp(1f, 0f, (pente - PenteLibreForet) / (PenteMaxForet - PenteLibreForet));
            if (fPente <= 0f || (pente > PenteRocheForet && sol.Roche(x, z) > RocheMaxForet) || sol.Desert(x, z) > SolDesertMax) return 0f;
            float versant = pente > 1e-4f ? -g.y / pente : 0f;
            float fVersant = 1f + (versant > 0f ? (FacteurVersantNord - 1f) * versant : (1f - FacteurVersantSud) * versant) * Lisse(pente / PenteOrientation);
            float creux = Mathf.Clamp((sol.HauteurAdoucie(x, z) - altitude) / EcartFormeArbres, -1f, 1f);
            float fForme = creux > 0f ? Mathf.Lerp(1f, FacteurCreux, creux) : Mathf.Lerp(1f, FacteurCrete, -creux);
            float fAltitude = altitude <= AltitudeForetCollines ? 1f : Mathf.Lerp(1f, 0.3f, (altitude - AltitudeForetCollines) / (AltitudeLimiteForet - AltitudeForetCollines));
            return fPente * fVersant * fForme * fAltitude;
        }

        // ───── Les scènes ─────

        // Les scènes du jeu qui utilisent ce terrain (le même fichier de données : retirer ses sapins les touche toutes).
        static List<string> ScenesDuTerrain(string cheminTerrain) =>
            AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Ranch/Scenes" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(s => AssetDatabase.GetDependencies(s, false).Contains(cheminTerrain))
                .ToList();

        // Fait « action » dans la scène (ouverte à côté si elle ne l'est pas, puis refermée), et l'enregistre.
        static string DansChaqueScene(string chemin, Func<Scene, string> action)
        {
            var scene = SceneManager.GetSceneByPath(chemin);
            bool ouverte = scene.IsValid() && scene.isLoaded;
            if (!ouverte) scene = EditorSceneManager.OpenScene(chemin, OpenSceneMode.Additive);
            string bilan = $"{scene.name} : {action(scene)}";
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            if (!ouverte) EditorSceneManager.CloseScene(scene, true);
            return bilan;
        }

        static string PoserForetDansScene(Scene scene, ForetDesCollinesDonnees foret, PiedsRetires retires)
        {
            foreach (var racine in scene.GetRootGameObjects())
                if (racine.name == NomForetCollines) UnityEngine.Object.DestroyImmediate(racine);
            var objet = new GameObject(NomForetCollines);
            SceneManager.MoveGameObjectToScene(objet, scene);
            var composant = objet.AddComponent<ForetDesCollines>();
            var so = new SerializedObject(composant);
            so.FindProperty("donnees").objectReferenceValue = foret;
            so.ApplyModifiedPropertiesWithoutUndo();
            int coupees = 0;
            foreach (var c in CapsulesDesTroncs(scene))
                if (c.enabled && retires.Contient(c.transform.TransformPoint(c.center))) { c.enabled = false; coupees++; }
            return $"forêt posée, {coupees} capsules de troncs coupées";
        }

        static string RetirerForetDeScene(Scene scene, PiedsRetires retires)
        {
            int objets = 0, rallumees = 0;
            foreach (var racine in scene.GetRootGameObjects())
                if (racine.name == NomForetCollines) { UnityEngine.Object.DestroyImmediate(racine); objets++; }
            foreach (var c in CapsulesDesTroncs(scene))
                if (!c.enabled && retires.Contient(c.transform.TransformPoint(c.center))) { c.enabled = true; rallumees++; }
            return $"forêt retirée ({objets}), {rallumees} capsules rallumées";
        }

        static IEnumerable<CapsuleCollider> CapsulesDesTroncs(Scene scene)
        {
            foreach (var racine in scene.GetRootGameObjects())
                if (racine.name == RacineCollisionsArbres)
                    foreach (var c in racine.GetComponentsInChildren<CapsuleCollider>(true)) yield return c;
        }

        // Les pieds des sapins retirés, rangés par cases de 2 m : une capsule de tronc est la leur si son centre est à moins de 0,5 m (en plan).
        class PiedsRetires
        {
            readonly Dictionary<(int, int), List<Vector2>> cases = new Dictionary<(int, int), List<Vector2>>();

            public PiedsRetires(IEnumerable<Arbre> arbres)
            {
                foreach (var a in arbres)
                {
                    var cle = (Mathf.FloorToInt(a.pied.x / 2f), Mathf.FloorToInt(a.pied.z / 2f));
                    if (!cases.TryGetValue(cle, out var l)) cases[cle] = l = new List<Vector2>();
                    l.Add(new Vector2(a.pied.x, a.pied.z));
                }
            }

            public bool Contient(Vector3 p)
            {
                int ci = Mathf.FloorToInt(p.x / 2f), cj = Mathf.FloorToInt(p.z / 2f);
                for (int i = -1; i <= 1; i++)
                    for (int j = -1; j <= 1; j++)
                        if (cases.TryGetValue((ci + i, cj + j), out var l))
                            foreach (var q in l)
                                if ((q - new Vector2(p.x, p.z)).sqrMagnitude < 0.25f) return true;
                return false;
            }
        }

        // ───── Le relevé ─────

        static ReleveForet LireReleveForet(out string dossier)
        {
            dossier = File.Exists(FichierDernierForet) ? File.ReadAllText(FichierDernierForet).Trim() : null;
            string fichier = dossier != null ? Path.Combine(dossier, "sapins-retires.json") : null;
            return fichier != null && File.Exists(fichier) ? JsonUtility.FromJson<ReleveForet>(File.ReadAllText(fichier)) : null;
        }

        // Rend au terrain les sapins du relevé (ceux qui y sont déjà ne sont pas doublés) ; rend leur nombre.
        static int RemettreSapinsDansTerrain(TerrainData donnees, ReleveForet releve)
        {
            if (releve == null || releve.sapins.Count == 0) return 0;
            var deja = new HashSet<(int, int, int)>(donnees.treeInstances.Select(a =>
                (Mathf.RoundToInt(a.position.x * 1e5f), Mathf.RoundToInt(a.position.z * 1e5f), a.prototypeIndex)));
            var ajout = new List<TreeInstance>();
            foreach (var s in releve.sapins)
            {
                if (deja.Contains((Mathf.RoundToInt(s.position.x * 1e5f), Mathf.RoundToInt(s.position.z * 1e5f), s.sorte))) continue;
                ajout.Add(new TreeInstance
                {
                    position = s.position, widthScale = s.largeur, heightScale = s.hauteur, rotation = s.rotation, prototypeIndex = s.sorte,
                    color = s.couleur, lightmapColor = s.couleurLumiere,
                });
            }
            if (ajout.Count == 0) return 0;
            donnees.SetTreeInstances(donnees.treeInstances.Concat(ajout).ToArray(), false);
            EditorUtility.SetDirty(donnees);
            foreach (var t in UnityEngine.Object.FindObjectsByType<Terrain>(FindObjectsSortMode.None))
                if (t.terrainData == donnees) t.Flush();
            return ajout.Count;
        }
    }
}

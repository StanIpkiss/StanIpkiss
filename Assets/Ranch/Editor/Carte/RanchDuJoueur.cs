using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Ranch.Editeur
{
    using Arbre = ForetDesCollinesDonnees.Arbre;

    // LE RANCH DU JOUEUR (2026-12-29, Docs/Vision.md « Le ranch : un seul », Docs/Generateurs.md) : un seul terrain pour tout le jeu, le « Grand ranch » du
    // sud. « Ranch > Carte > Le ranch du joueur : tout poser » (CartePrincipale ouverte), une copie de la scène et du terrain d'abord :
    //  1. le sol : l'ancien lac comblé, un petit lac à la place, une cour plate, une allée en pente douce depuis la route ;
    //  2. la vraie clôture blanche tout autour (les lisses en bois de la vallée sont retirées là) ; la forêt partout, sauf la clairière et la vue sur la ville ;
    //  3. le petit ranch DÉMÉNAGE : sa maison (PC, lit), sa zone, son poulailler et sa source gardent leurs branchements ; le reste est éteint, pas supprimé ;
    //  4. le pick-up et une remorque, John devant sa cabane ; plus aucun terrain à vendre.
    // Relançable : le sol, la peinture et le déménagement ne se font qu'UNE fois (repère : le groupe NomRanchJoueur) ; la clôture et la forêt sont refaites.
    // Le sol fait ici est une « retouche » pour les passes de la carte (RetouchesTerrain) : elles le gardent.
    public static partial class ConstructeurScene
    {
        const string NomRanchJoueur = "Ranch du joueur", NomArbresRanch = "Arbres du ranch (en série)", NomTroncsRanch = "Troncs des arbres du ranch";
        const string CheminArbresRanch = DossierCarte + "/ArbresRanch.asset", CheminClotureRanch = DossierCarte + "/ClotureRanch.asset";

        // Le terrain (scène : x, z), et tout ce qu'on y pose. La rive de l'ancien lac donne la hauteur de la cour.
        static readonly Rect TerrainRanch = Rect.MinMaxRect(RanchX - DemiPlan, DemiPlan - RanchY - RanchProfondeur, RanchX - DemiPlan + RanchLargeur, DemiPlan - RanchY);
        const float RiveRanch = 69.2f;
        static readonly Vector2 CentreLacRanch = new Vector2(388f, -662f), RayonsLacRanch = new Vector2(22f, 15f);
        static readonly Vector2 CentreCourRanch = new Vector2(333f, -655f), DemiCourRanch = new Vector2(25f, 22f);
        static readonly Vector2 CentreClairiere = new Vector2(350f, -657f), DemiClairiere = new Vector2(44f, 26f);
        // De la route à la cour. L'entrée n'est pas au milieu de la façade : là, le talus monte à 31 % ; ici l'allée monte à 14 %.
        static readonly Vector2[] AlleeRanch =
        {
            new Vector2(256f, -594f), new Vector2(256f, -605f), new Vector2(263f, -613f), new Vector2(278f, -622f), new Vector2(296f, -632f), new Vector2(312f, -643f),
        };
        const float PorteRanch = 256f, DemiPorteRanch = 3.5f, DemiAlleeRanch = 3.4f, RaccordAllee = 13f;

        static readonly Vector2 PlaceCabane = new Vector2(334f, -674f), PlacePoulailler = new Vector2(353f, -660f), PlaceSource = new Vector2(343.5f, -667f);
        static readonly Vector2 PlaceJohn = new Vector2(334f, -659f), PlacePickUp = new Vector2(317f, -648f), SensPickUp = new Vector2(-0.72f, 0.69f);

        [OutilRanch("Ranch/Carte/Le ranch du joueur : tout poser (carte principale)")]
        public static void PoserRanchDuJoueur()
        {
            if (ArreterLePlayPuis(PoserRanchDuJoueur)) return;
            var scene = EditorSceneManager.GetActiveScene();
            var terrain = TerrainJeu.Principal;
            string cheminRelief = DossierCarte + "/Relief.asset";
            if (scene.name != "CartePrincipale" || !terrain || AssetDatabase.GetAssetPath(terrain.terrainData) != cheminRelief)
            {
                EditorUtility.DisplayDialog("Le ranch du joueur", "Ouvre la carte principale d'abord.", "OK");
                return;
            }
            // Tout ce qu'il faut, vérifié AVANT de toucher à quoi que ce soit.
            var lieux = GameObject.Find("Lieux")?.transform;
            var poste = lieux ? lieux.GetComponentsInChildren<PosteDeGestion>(false).FirstOrDefault(p => PrefabUtility.GetOutermostPrefabInstanceRoot(p.gameObject)?.name == NomMaisonTonTerrain) : null;
            var maison = poste ? PrefabUtility.GetOutermostPrefabInstanceRoot(poste.gameObject).transform : null;
            var zone = poste ? new SerializedObject(poste).FindProperty("zone").objectReferenceValue as ZoneRanch : null;
            var john = Object.FindAnyObjectByType<Joueur>();
            var poulailler = scene.GetRootGameObjects().FirstOrDefault(o => o.name == "Poulailler du terrain")?.transform;
            var remorque = TrouverPrefab("Remorque");
            var sortes = AssetDatabase.LoadAssetAtPath<ForetDesCollinesDonnees>(CheminDonneesArbresZone)?.sortes;
            var manque = new List<string>();
            void Verifier(bool la, string quoi) { if (!la) manque.Add(quoi); }
            Verifier(lieux, "le groupe « Lieux »");
            Verifier(maison, "la maison de ton terrain, avec son PC");
            Verifier(zone, "la zone de son PC");
            Verifier(john, "John");
            Verifier(poulailler, "le poulailler du terrain");
            Verifier(remorque, "le prefab Remorque");
            Verifier(sortes != null && sortes.Length > 0 && sortes.All(s => s), "les sapins de la carte (ArbresZone)");
            if (manque.Count > 0)
            {
                Debug.LogError($"Le ranch du joueur : il manque {string.Join(", ", manque)} : rien n'est touché.");
                EditorUtility.DisplayDialog("Le ranch du joueur", "Rien n'est touché. Il manque dans la carte :\n\n" + string.Join("\n", manque), "OK");
                return;
            }
            var groupe = lieux.Find(NomRanchJoueur);
            bool premiere = !groupe;
            if (!EditorUtility.DisplayDialog("Le ranch du joueur",
                    (premiere
                        ? "Le ranch du sud devient LE ranch de John : petit lac, forêt, clôture blanche, allée, cabane (PC et lit), un poulailler, le pick-up et une remorque.\n\n" +
                          "L'ancien petit ranch s'en va, et plus aucun terrain n'est à vendre."
                        : "Il est déjà posé : la clôture et la forêt sont refaites. Le sol, la cabane et le reste ne bougent pas.") +
                    "\n\nLa scène est enregistrée. Une copie de la scène et du terrain est faite avant, dans Sauvegardes/.", "C'est parti", "Annuler")) return;
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
            string copie = SauvegardeAvant.Faire("ranch-du-joueur", scene.path, cheminRelief);
            if (copie == null) { Debug.LogError("Le ranch du joueur : la copie de sécurité a échoué : rien n'est touché."); return; }

            var bilan = new List<string>();
            try
            {
                float Sol(Vector2 p) => terrain.SampleHeight(new Vector3(p.x, 0f, p.y)) + terrain.transform.position.y;
                var allee = LisserAllee();
                if (premiere)
                {
                    EditorUtility.DisplayProgressBar("Le ranch du joueur", "Le sol, le petit lac et l'allée", 0.1f);
                    groupe = new GameObject(NomRanchJoueur).transform;
                    groupe.SetParent(lieux, true);
                    bilan.Add(FaconnerSolRanch(terrain, allee));
                    PoserPetitLac(lieux);
                    PeindreSolRanch(terrain, allee);
                    bilan.Add(HerbeDuRanch(terrain, allee));
                }
                Physics.SyncTransforms();
                EditorUtility.DisplayProgressBar("Le ranch du joueur", "La clôture blanche", 0.4f);
                bilan.Add(RetirerClotureBois(lieux));
                bilan.Add(PoserClotureBlanche(groupe, Sol));
                EditorUtility.DisplayProgressBar("Le ranch du joueur", "La forêt", 0.6f);
                bilan.Add(PlanterForetRanch(groupe, sortes, allee, Sol));
                if (premiere)
                {
                    EditorUtility.DisplayProgressBar("Le ranch du joueur", "Le déménagement", 0.8f);
                    bilan.Add(DemenagerPetitRanch(scene, lieux, maison, zone, poulailler, john.transform, remorque, Sol));
                    HerbeAncienRanch(terrain);
                }
                bilan.Add(RetirerTerrainsAVendre());
                foreach (var dessin in Object.FindObjectsByType<HerbeDessinee>(FindObjectsInactive.Include, FindObjectsSortMode.None)) dessin.Rafraichir();
                EditorUtility.SetDirty(terrain.terrainData);
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }
            string texte = $"Le ranch du joueur ({DateTime.Now:yyyy-MM-dd HH:mm}) : {(premiere ? "posé" : "clôture et forêt refaites")}.\n  " +
                           string.Join("\n  ", bilan) + $"\n  Copie d'avant : {copie}/";
            Debug.Log(texte);
            Directory.CreateDirectory("Logs/Tests");
            File.WriteAllText("Logs/Tests/ranch_du_joueur.txt", texte + "\n", System.Text.Encoding.UTF8);
            var vue = SceneView.lastActiveSceneView;
            if (vue) vue.LookAt(new Vector3(CentreCourRanch.x, RiveRanch, CentreCourRanch.y), Quaternion.Euler(35f, 150f, 0f), 55f);
            // La partie sauvée a été faite sur l'ancien petit ranch : elle remettrait la maison et John là-bas (il choisit, elle est mise de côté).
            if (premiere) NouvellePartieCarte();
        }

        // ───── 1. Le sol ─────

        static List<Vector2> LisserAllee()
        {
            var points = new List<Vector2>();
            foreach (var p in AxeVoieSud(AlleeRanch.Select(s => new Vector2(s.x + DemiPlan, DemiPlan - s.y)).ToArray())) points.Add(PlanVersScene(p));
            // un point tous les 0,5 m : la pente et les bords sont réguliers
            var fins = new List<Vector2>();
            for (int k = 0; k + 1 < points.Count; k++)
            {
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(points[k], points[k + 1]) / 0.5f));
                for (int i = 0; i < n; i++) fins.Add(Vector2.Lerp(points[k], points[k + 1], i / (float)n));
            }
            fins.Add(points[points.Count - 1]);
            return fins;
        }

        static float DistanceA(List<Vector2> axe, Vector2 p)
        {
            float d = float.MaxValue;
            foreach (var q in axe) d = Mathf.Min(d, (q - p).sqrMagnitude);
            return Mathf.Sqrt(d);
        }

        static float Ellipse(Vector2 p, Vector2 centre, Vector2 rayons) => new Vector2((p.x - centre.x) / rayons.x, (p.y - centre.y) / rayons.y).magnitude;
        static float HorsDuCarre(Vector2 p, Vector2 centre, Vector2 demi) =>
            new Vector2(Mathf.Max(Mathf.Abs(p.x - centre.x) - demi.x, 0f), Mathf.Max(Mathf.Abs(p.y - centre.y) - demi.y, 0f)).magnitude;
        static float AncienLac(Vector2 p) => DistanceLacSud(p.x, p.y);
        static float NouveauLac(Vector2 p) => Ellipse(p, CentreLacRanch, RayonsLacRanch);
        const float NiveauLacRanch = RiveRanch - 0.35f;

        // L'ancien trou comblé, la cour à plat, le petit lac creusé, l'allée en pente régulière, puis les talus trop raides adoucis.
        static string FaconnerSolRanch(Terrain terrain, List<Vector2> allee)
        {
            var donnees = terrain.terrainData;
            Vector3 origine = terrain.transform.position;
            float pas = donnees.size.x / (donnees.heightmapResolution - 1), hMax = donnees.size.y;
            var bornes = Rect.MinMaxRect(225f, -735f, 445f, -585f);
            int i0 = Mathf.FloorToInt((bornes.xMin - origine.x) / pas), i1 = Mathf.CeilToInt((bornes.xMax - origine.x) / pas);
            int j0 = Mathf.FloorToInt((bornes.yMin - origine.z) / pas), j1 = Mathf.CeilToInt((bornes.yMax - origine.z) / pas);
            int nx = i1 - i0 + 1, ny = j1 - j0 + 1;
            var h = donnees.GetHeights(i0, j0, nx, ny);
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) h[j, i] = h[j, i] * hMax + origine.y;
            Vector2 Ou(int i, int j) => new Vector2(origine.x + (i0 + i) * pas, origine.z + (j0 + j) * pas);
            float Lire(Vector2 p)
            {
                float u = (p.x - origine.x) / pas - i0, v = (p.y - origine.z) / pas - j0;
                int i = Mathf.Clamp((int)u, 0, nx - 2), j = Mathf.Clamp((int)v, 0, ny - 2);
                return Mathf.Lerp(Mathf.Lerp(h[j, i], h[j, i + 1], u - i), Mathf.Lerp(h[j + 1, i], h[j + 1, i + 1], u - i), v - j);
            }

            const float cour = RiveRanch + 0.1f;
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    var p = Ou(i, j);
                    float ancien = AncienLac(p);
                    if (ancien < 1.45f) h[j, i] = Mathf.Max(h[j, i], Mathf.Lerp(RiveRanch, h[j, i], Lisse((ancien - 1.15f) / 0.3f)));
                    h[j, i] = Mathf.Lerp(cour, h[j, i], Lisse(HorsDuCarre(p, CentreCourRanch, DemiCourRanch) / 16f));
                    float lac = NouveauLac(p);
                    if (lac < 1f) h[j, i] = NiveauLacRanch - 0.05f - ProfondeurLac * (1f - lac * lac);
                    else if (lac < 1.6f) h[j, i] = Mathf.Lerp(NiveauLacRanch + 0.15f, h[j, i], Lisse((lac - 1f) / 0.6f));
                }

            // L'allée : une pente régulière du bord de la route à la cour ; la route ne bouge pas.
            var route = AxeRouteSud().Select(PlanVersScene).Where(p => bornes.Contains(p)).ToList();
            var abscisses = new float[allee.Count];
            for (int k = 1; k < allee.Count; k++) abscisses[k] = abscisses[k - 1] + Vector2.Distance(allee[k - 1], allee[k]);
            float longueur = abscisses[allee.Count - 1], depart = Lire(allee[0]);
            var poids = new float[ny, nx];
            var cible = new float[ny, nx];
            int rayon = Mathf.CeilToInt((DemiAlleeRanch + RaccordAllee) / pas) + 1;
            for (int k = 0; k < allee.Count; k++)
            {
                float t = abscisses[k] / longueur, voulu = Mathf.Lerp(depart, cour, 0.75f * t + 0.25f * Lisse(t));
                int ci = Mathf.RoundToInt((allee[k].x - origine.x) / pas) - i0, cj = Mathf.RoundToInt((allee[k].y - origine.z) / pas) - j0;
                for (int j = Mathf.Max(0, cj - rayon); j <= Mathf.Min(ny - 1, cj + rayon); j++)
                    for (int i = Mathf.Max(0, ci - rayon); i <= Mathf.Min(nx - 1, ci + rayon); i++)
                    {
                        float w = 1f - Lisse((Vector2.Distance(Ou(i, j), allee[k]) - DemiAlleeRanch) / RaccordAllee);
                        if (w <= poids[j, i]) continue;
                        poids[j, i] = w;
                        cible[j, i] = voulu;
                    }
            }
            var fixe = new bool[ny, nx];
            var aAdoucir = Rect.MinMaxRect(236f, -724f, 432f, -600f);
            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    var p = Ou(i, j);
                    float d = DistanceA(route, p);
                    h[j, i] = Mathf.Lerp(h[j, i], cible[j, i], poids[j, i] * Lisse((d - DemiLargeurRouteSud) / 3f));
                    fixe[j, i] = i == 0 || j == 0 || i == nx - 1 || j == ny - 1 || !aAdoucir.Contains(p) || d < DemiLargeurRouteSud * 2f
                                 || HorsDuCarre(p, CentreCourRanch, DemiCourRanch) < 1f || NouveauLac(p) < 1.35f || DistanceA(allee, p) < DemiAlleeRanch + 0.6f;
                }

            // Les talus de plus de 38 % s'adoucissent, petit à petit.
            for (int passe = 0; passe < 60; passe++)
            {
                var avant = (float[,])h.Clone();
                for (int j = 1; j < ny - 1; j++)
                    for (int i = 1; i < nx - 1; i++)
                    {
                        if (fixe[j, i]) continue;
                        float c = avant[j, i], a = avant[j, i + 1], b = avant[j, i - 1], e = avant[j + 1, i], f = avant[j - 1, i];
                        if (Mathf.Max(Mathf.Abs(a - c), Mathf.Abs(b - c), Mathf.Abs(e - c), Mathf.Abs(f - c)) < 0.38f * pas) continue;
                        h[j, i] = c + 0.5f * ((a + b + e + f) / 4f - c);
                    }
            }

            // Ce qui est posé sur ce sol (paysage, bêtes sauvages) le suit.
            var objets = ObjetsSurLeSolDe(bornes.xMin + DemiPlan, bornes.xMax + DemiPlan, DemiPlan - bornes.yMax, DemiPlan - bornes.yMin);
            var ancienSol = objets.Select(o => terrain.SampleHeight(o.position)).ToArray();
            for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++) h[j, i] = Mathf.Clamp01((h[j, i] - origine.y) / hMax);
            donnees.SetHeights(i0, j0, h);
            terrain.Flush();
            for (int k = 0; k < objets.Count; k++) objets[k].position += Vector3.up * (terrain.SampleHeight(objets[k].position) - ancienSol[k]);
            return $"sol : lac de {LacRayonX * 2f:0} × {LacRayonY * 2f:0} m réduit à {RayonsLacRanch.x * 2f:0} × {RayonsLacRanch.y * 2f:0} m ; cour plate de {DemiCourRanch.x * 2f:0} × {DemiCourRanch.y * 2f:0} m ; " +
                   $"allée de {longueur:0} m, {100f * (cour - depart) / longueur:0} % en moyenne.";
        }

        // L'eau du ranch : le même objet (matériau du fleuve), à la taille du petit lac.
        static void PoserPetitLac(Transform lieux)
        {
            var objet = lieux.Find(NomEauRanch);
            if (!objet)
            {
                objet = new GameObject(NomEauRanch, typeof(MeshFilter), typeof(MeshRenderer)).transform;
                objet.SetParent(lieux, true);
                objet.GetComponent<MeshRenderer>().sharedMaterial = MateriauEauFleuve();
            }
            const int cotes = 48;
            var sommets = new List<Vector3> { Vector3.zero };
            var triangles = new List<int>();
            for (int k = 0; k < cotes; k++)
            {
                float angle = k * Mathf.PI * 2f / cotes;
                sommets.Add(new Vector3(Mathf.Cos(angle) * RayonsLacRanch.x * 1.06f, 0f, Mathf.Sin(angle) * RayonsLacRanch.y * 1.06f));
                triangles.AddRange(new[] { 0, 1 + (k + 1) % cotes, 1 + k });
            }
            var maillage = new Mesh { name = NomEauRanch };
            maillage.SetVertices(sommets);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateNormals();
            maillage.RecalculateBounds();
            GameObjectUtility.SetStaticEditorFlags(objet.gameObject, 0);
            objet.SetPositionAndRotation(new Vector3(CentreLacRanch.x, NiveauLacRanch, CentreLacRanch.y), Quaternion.identity);
            objet.localScale = Vector3.one;
            objet.GetComponent<MeshFilter>().sharedMesh = maillage;
        }

        // La terre battue : l'allée, le milieu de la cour, et un sentier jusqu'à la porte de la cabane. 0 : de l'herbe ; 1 : de la terre.
        static float TerreRanch(Vector2 p, float dAllee)
        {
            float bord = 1.6f * (Mathf.PerlinNoise(p.x * 0.35f + 4f, p.y * 0.35f + 9f) - 0.5f);
            float terre = 1f - Lisse((dAllee + bord - 2.9f) / 1.6f);
            terre = Mathf.Max(terre, 1f - Lisse((Ellipse(p, new Vector2(322f, -651f), new Vector2(13f, 9.5f)) - 1f) * 9f + bord));
            float sentier = Mathf.Min(DistanceSegment(p, new Vector2(327f, -657f), PlaceCabane + new Vector2(0f, 3f)), DistanceSegment(p, new Vector2(332f, -655f), PlacePoulailler + new Vector2(-4f, 0f)));
            return Mathf.Max(terre, 1f - Lisse((sentier + bord - 0.9f) / 0.9f));
        }

        static void PeindreSolRanch(Terrain terrain, List<Vector2> allee)
        {
            var donnees = terrain.terrainData;
            Vector3 origine = terrain.transform.position;
            int terre = System.Array.FindIndex(donnees.terrainLayers, l => l && l.name == "Terre");
            if (terre < 0) { Debug.LogWarning("Le ranch du joueur : couche « Terre » introuvable, l'allée n'est pas peinte."); return; }
            int a = donnees.alphamapResolution, couches = donnees.alphamapLayers;
            float pas = donnees.size.x / a;
            int i0 = Mathf.FloorToInt((240f - origine.x) / pas), i1 = Mathf.CeilToInt((440f - origine.x) / pas);
            int j0 = Mathf.FloorToInt((-725f - origine.z) / pas), j1 = Mathf.CeilToInt((-590f - origine.z) / pas);
            var sol = donnees.GetAlphamaps(i0, j0, i1 - i0 + 1, j1 - j0 + 1);
            // le fond de l'ancien lac reprend le sol du pré, 130 m plus à l'ouest
            int decalage = Mathf.RoundToInt(130f / pas);
            var pre = donnees.GetAlphamaps(i0 - decalage, j0, i1 - i0 + 1, j1 - j0 + 1);
            for (int j = 0; j <= j1 - j0; j++)
                for (int i = 0; i <= i1 - i0; i++)
                {
                    var p = new Vector2(origine.x + (i0 + i + 0.5f) * pas, origine.z + (j0 + j + 0.5f) * pas);
                    float comble = 1f - Lisse((AncienLac(p) - 1.2f) / 0.3f), w = TerreRanch(p, DistanceA(allee, p));
                    // les rives du petit lac : un liseré de terre
                    w = Mathf.Max(w, 0.8f * (1f - Lisse((NouveauLac(p) - 1.03f) / 0.1f)));
                    for (int l = 0; l < couches; l++)
                        sol[j, i, l] = Mathf.Lerp(Mathf.Lerp(sol[j, i, l], pre[j, i, l], comble), l == terre ? 1f : 0f, w);
                }
            donnees.SetAlphamaps(i0, j0, sol);
        }

        // L'herbe : elle pousse sur l'ancien fond du lac, pas sur la terre battue ni dans l'eau.
        static string HerbeDuRanch(Terrain terrain, List<Vector2> allee)
        {
            int semees = 0, vides = 0;
            RevoirHerbe(terrain, Rect.MinMaxRect(240f, -725f, 440f, -592f), (p, vide) =>
            {
                float lac = NouveauLac(p);
                if (lac < 1.12f || TerreRanch(p, DistanceA(allee, p)) > 0.35f) { vides++; return -1; }
                if (AncienLac(p) > 1.3f || !vide) return 0;
                semees++;
                return 1;
            });
            return $"herbe : semée sur {semees} cases de l'ancien lac, retirée de {vides} cases (terre battue, eau).";
        }

        // L'ancien petit ranch : l'herbe repousse là où étaient la maison et le poulailler.
        static void HerbeAncienRanch(Terrain terrain) => RevoirHerbe(terrain, Rect.MinMaxRect(-8f, 79f, 16f, 106.5f), (_, vide) => vide ? 1 : 0);

        // « choix » (place, déjà vide ?) : 1 semer, -1 vider, 0 laisser.
        static void RevoirHerbe(Terrain terrain, Rect zone, Func<Vector2, bool, int> choix)
        {
            var donnees = terrain.terrainData;
            int n = donnees.detailWidth, nombre = donnees.detailPrototypes.Length;
            if (n == 0 || nombre != 4) return;
            Vector3 origine = terrain.transform.position, taille = donnees.size;
            float cote = taille.x / n;
            int i0 = Mathf.Clamp(Mathf.FloorToInt((zone.xMin - origine.x) / cote), 0, n - 1), i1 = Mathf.Clamp(Mathf.CeilToInt((zone.xMax - origine.x) / cote), 0, n - 1);
            int j0 = Mathf.Clamp(Mathf.FloorToInt((zone.yMin - origine.z) / cote), 0, n - 1), j1 = Mathf.Clamp(Mathf.CeilToInt((zone.yMax - origine.z) / cote), 0, n - 1);
            int l = i1 - i0 + 1, h = j1 - j0 + 1;
            var couches = new int[nombre][,];
            for (int c = 0; c < nombre; c++) couches[c] = donnees.GetDetailLayer(i0, j0, l, h, c);
            for (int j = 0; j < h; j++)
                for (int i = 0; i < l; i++)
                {
                    bool vide = true;
                    for (int c = 0; c < nombre; c++) vide &= couches[c][j, i] == 0;
                    var p = new Vector2(origine.x + (i0 + i + 0.5f) * cote, origine.z + (j0 + j + 0.5f) * cote);
                    int quoi = choix(p, vide);
                    if (quoi == 0) continue;
                    var touffes = quoi > 0 ? TouffesNaturelles(p.x, p.y, donnees.GetSteepness((i0 + i + 0.5f) / n, (j0 + j + 0.5f) / n), cote * cote, i0 + i, j0 + j) : new int[nombre];
                    for (int c = 0; c < nombre; c++) couches[c][j, i] = touffes[c];
                }
            for (int c = 0; c < nombre; c++) donnees.SetDetailLayer(i0, j0, c, couches[c]);
        }

        // ───── 2. La clôture et la forêt ─────

        // Les lisses en bois de la vallée ne font qu'un maillage : celles du ranch en sortent, les autres prés gardent les leurs.
        static string RetirerClotureBois(Transform lieux)
        {
            var piquets = lieux.Find("Piquets Grand ranch");
            if (piquets) piquets.gameObject.SetActive(false);
            var objet = lieux.Find($"{NomDecorVallee}/Clôtures");
            var filtre = objet ? objet.GetComponent<MeshFilter>() : null;
            var ancien = filtre ? filtre.sharedMesh : null;
            if (!ancien) return "clôture en bois : introuvable (déjà retirée ?).";
            if (!ancien.isReadable) return "clôture en bois : PAS retirée, son maillage n'est pas lisible.";
            var sommets = ancien.vertices;
            var normales = ancien.normals;
            var indices = ancien.triangles;
            var dedans = new Rect(TerrainRanch.xMin - 1.5f, TerrainRanch.yMin - 1.5f, TerrainRanch.width + 3f, TerrainRanch.height + 3f);
            var nouveaux = new int[sommets.Length];
            for (int k = 0; k < nouveaux.Length; k++) nouveaux[k] = -1;
            var gardes = new List<Vector3>();
            var gardesNormales = new List<Vector3>();
            var triangles = new List<int>();
            var repere = objet.localToWorldMatrix;
            for (int t = 0; t < indices.Length; t += 3)
            {
                Vector3 c = repere.MultiplyPoint3x4((sommets[indices[t]] + sommets[indices[t + 1]] + sommets[indices[t + 2]]) / 3f);
                if (dedans.Contains(new Vector2(c.x, c.z))) continue;
                for (int s = 0; s < 3; s++)
                {
                    int i = indices[t + s];
                    if (nouveaux[i] < 0)
                    {
                        nouveaux[i] = gardes.Count;
                        gardes.Add(sommets[i]);
                        if (normales.Length == sommets.Length) gardesNormales.Add(normales[i]);
                    }
                    triangles.Add(nouveaux[i]);
                }
            }
            int retires = (indices.Length - triangles.Count) / 3;
            if (retires == 0) return "clôture en bois : déjà retirée.";
            var maillage = new Mesh { name = ancien.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            maillage.SetVertices(gardes);
            maillage.SetTriangles(triangles, 0);
            if (gardesNormales.Count == gardes.Count) maillage.SetNormals(gardesNormales); else maillage.RecalculateNormals();
            maillage.RecalculateBounds();
            filtre.sharedMesh = maillage;
            return $"clôture en bois retirée autour du ranch ({retires / 12} morceaux ; les autres prés gardent la leur).";
        }

        // La même clôture blanche que chez Stanley (poteau de 1,3 m, deux lisses), qui suit le sol ; ouverte à l'allée, entre deux grands poteaux.
        static string PoserClotureBlanche(Transform groupe, Func<Vector2, float> sol)
        {
            var ancienne = groupe.Find("Clôture blanche");
            if (ancienne) Object.DestroyImmediate(ancienne.gameObject);
            AssetDatabase.DeleteAsset(CheminClotureRanch);
            var racine = new GameObject("Clôture blanche").transform;
            racine.SetParent(groupe, true);
            var materiau = MateriauExistant("ClotureBlanche", new Color(0.95f, 0.95f, 0.93f));

            var t = TerrainRanch;
            var coins = new[]
            {
                new Vector2(PorteRanch + DemiPorteRanch, t.yMax), new Vector2(t.xMax, t.yMax), new Vector2(t.xMax, t.yMin),
                new Vector2(t.xMin, t.yMin), new Vector2(t.xMin, t.yMax), new Vector2(PorteRanch - DemiPorteRanch, t.yMax),
            };
            var poteaux = new List<Vector2>();
            for (int c = 0; c + 1 < coins.Length; c++)
            {
                int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(coins[c], coins[c + 1]) / 2.5f));
                for (int k = 0; k < n; k++) poteaux.Add(Vector2.Lerp(coins[c], coins[c + 1], k / (float)n));
            }
            poteaux.Add(coins[coins.Length - 1]);
            Vector3 Pied(Vector2 p) => new Vector3(p.x, sol(p), p.y);

            const int parMorceau = 12;
            Mesh principal = null;
            int morceaux = 0;
            for (int debut = 0; debut < poteaux.Count - 1; debut += parMorceau)
            {
                int fin = Mathf.Min(debut + parMorceau, poteaux.Count - 1);
                var formes = new BoitesRanch();
                var mur = new BoitesRanch();
                for (int k = debut; k <= fin; k++)
                {
                    Vector3 a = Pied(poteaux[k]);
                    bool entree = k == 0 || k == poteaux.Count - 1;
                    // (le poteau du bout appartient au morceau suivant, sauf le dernier)
                    if (entree)
                    {
                        formes.Ajouter(a - Vector3.up * 0.4f, a + Vector3.up * 2.4f, Vector3.right * 0.15f, Vector3.forward * 0.15f);
                        formes.Ajouter(a + Vector3.up * 2.4f, a + Vector3.up * 2.5f, Vector3.right * 0.21f, Vector3.forward * 0.21f);
                        mur.Ajouter(a - Vector3.up * 0.4f, a + Vector3.up * 2.4f, Vector3.right * 0.15f, Vector3.forward * 0.15f);
                    }
                    else if (k < fin) formes.Ajouter(a - Vector3.up * 0.3f, a + Vector3.up * 1.3f, Vector3.right * 0.075f, Vector3.forward * 0.075f);
                    if (k == fin) continue;
                    Vector3 b = Pied(poteaux[k + 1]), sens = (b - a).normalized;
                    Vector3 cote = Vector3.Cross(Vector3.up, sens).normalized, haut = Vector3.Cross(sens, cote);
                    foreach (float y in new[] { 0.45f, 1f }) formes.Ajouter(a + Vector3.up * y, b + Vector3.up * y, cote * 0.04f, haut * 0.06f);
                    // ce qu'on ne traverse pas : un mur fin, du sol au haut des poteaux
                    mur.Ajouter(a + Vector3.up * 0.5f, b + Vector3.up * 0.5f, cote * 0.1f, Vector3.up * 0.8f);
                }
                var maillage = formes.Maillage($"Clôture du ranch {morceaux}");
                var solide = mur.Maillage($"Clôture du ranch {morceaux} (solide)");
                if (!principal) AssetDatabase.CreateAsset(principal = maillage, CheminClotureRanch);
                else AssetDatabase.AddObjectToAsset(maillage, CheminClotureRanch);
                AssetDatabase.AddObjectToAsset(solide, CheminClotureRanch);
                var objet = new GameObject($"Clôture {morceaux}", typeof(MeshFilter), typeof(MeshRenderer), typeof(MeshCollider));
                objet.transform.SetParent(racine, true);
                objet.GetComponent<MeshFilter>().sharedMesh = maillage;
                objet.GetComponent<MeshRenderer>().sharedMaterial = materiau;
                objet.GetComponent<MeshCollider>().sharedMesh = solide;
                morceaux++;
            }
            RendreStatique(racine);
            return $"clôture blanche : {poteaux.Count} poteaux sur {2f * (t.width + t.height):0} m, une entrée de {DemiPorteRanch * 2f:0} m sur la route.";
        }

        // Des boîtes dans un seul maillage : de « a » à « b », avec ses deux demi-épaisseurs.
        class BoitesRanch
        {
            readonly List<Vector3> sommets = new List<Vector3>();
            readonly List<int> triangles = new List<int>();

            public void Ajouter(Vector3 a, Vector3 b, Vector3 u, Vector3 v)
            {
                if (Vector3.Dot(Vector3.Cross(u, v), b - a) > 0f) v = -v;   // (les faces vers l'extérieur)
                Vector3[] bas = { a - u - v, a + u - v, a + u + v, a - u + v }, haut = { b - u - v, b + u - v, b + u + v, b - u + v };
                for (int k = 0; k < 4; k++) Face(bas[k], bas[(k + 1) % 4], haut[(k + 1) % 4], haut[k]);
                Face(bas[3], bas[2], bas[1], bas[0]);
                Face(haut[0], haut[1], haut[2], haut[3]);
            }

            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = sommets.Count;
                sommets.AddRange(new[] { a, b, c, d });
                triangles.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }

            public Mesh Maillage(string nom)
            {
                var m = new Mesh { name = nom };
                m.SetVertices(sommets);
                m.SetTriangles(triangles, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }
        }

        // La clairière : la cour, ses abords et le petit lac ; et la vue sur la ville, depuis la cabane.
        static bool SansArbre(Vector2 p, List<Vector2> allee)
        {
            float bruit = 6f * (Mathf.PerlinNoise(p.x * 0.09f + 31f, p.y * 0.09f + 17f) - 0.5f);
            if (HorsDuCarre(p, CentreClairiere, DemiClairiere) < 8f + bruit || NouveauLac(p) < 1.4f || DistanceA(allee, p) < 7f) return true;
            return DistanceSegment(p, PlaceCabane, PlaceCabane + new Vector2(-204f, 515f).normalized * 90f) < 12f + bruit;
        }

        // Des sapins partout ailleurs, dessinés en série comme les autres arbres de la carte (ForetDesCollines) ; une capsule par tronc.
        static string PlanterForetRanch(Transform groupe, GameObject[] sortes, List<Vector2> allee, Func<Vector2, float> sol)
        {
            foreach (string nom in new[] { NomArbresRanch, NomTroncsRanch })
            {
                var ancien = groupe.Find(nom);
                if (ancien) Object.DestroyImmediate(ancien.gameObject);
            }
            var parts = sortes.Select(s => SapinsCarte.FirstOrDefault(c => s.name.StartsWith(c.nom)).part).ToArray();
            float total = parts.Sum();
            var capsules = sortes.Select(s => TrouverPrefab(s.name.Replace("_Terrain", ""))?.GetComponent<CapsuleCollider>()).ToArray();

            var hasard = new System.Random(20261229);
            float Hasard(float a, float b) => Mathf.Lerp(a, b, (float)hasard.NextDouble());
            var arbres = new List<Arbre>();
            var pieds = new List<Vector2>();
            for (int essai = 0; essai < 14000; essai++)
            {
                var p = new Vector2(Hasard(TerrainRanch.xMin + 3f, TerrainRanch.xMax - 3f), Hasard(TerrainRanch.yMin + 3f, TerrainRanch.yMax - 3f));
                // serrés par bosquets, plus espacés entre eux
                float ecart = Mathf.Lerp(4.6f, 8.5f, Lisse((Mathf.PerlinNoise(p.x * 0.028f + 70f, p.y * 0.028f + 12f) - 0.3f) / 0.45f));
                if (SansArbre(p, allee) || pieds.Any(q => (q - p).sqrMagnitude < ecart * ecart)) continue;
                float tirage = Hasard(0f, total);
                int sorte = 0;
                while (sorte < parts.Length - 1 && tirage > parts[sorte]) tirage -= parts[sorte++];
                float taille = Hasard(0.85f, 1.3f) * (Hasard(0f, 1f) < 0.15f ? 1.3f : 1f);
                pieds.Add(p);
                arbres.Add(new Arbre
                {
                    pied = new Vector3(p.x, sol(p) - EnfoncementArbre, p.y), rotation = Hasard(0f, Mathf.PI * 2f),
                    largeur = taille * Hasard(0.92f, 1.08f), hauteur = taille, sorte = sorte,
                });
            }

            var donnees = AssetDatabase.LoadAssetAtPath<ForetDesCollinesDonnees>(CheminArbresRanch);
            if (!donnees) AssetDatabase.CreateAsset(donnees = ScriptableObject.CreateInstance<ForetDesCollinesDonnees>(), CheminArbresRanch);
            donnees.sortes = sortes.ToArray();
            donnees.sapins = arbres.ToArray();
            donnees.pointes = new Arbre[0];
            donnees.cones = new Mesh[0];
            donnees.nappe = new Mesh[0];
            donnees.bilan = $"{arbres.Count} sapins du ranch du joueur ({DateTime.Now:yyyy-MM-dd HH:mm})";
            EditorUtility.SetDirty(donnees);
            AssetDatabase.SaveAssetIfDirty(donnees);

            var objet = new GameObject(NomArbresRanch);
            objet.transform.SetParent(groupe, true);
            var dessin = objet.AddComponent<ForetDesCollines>();
            var so = new SerializedObject(dessin);
            so.FindProperty("donnees").objectReferenceValue = donnees;
            so.FindProperty("cote").floatValue = CoteArbresZone;
            so.ApplyModifiedPropertiesWithoutUndo();
            dessin.Refaire();

            var troncs = new GameObject(NomTroncsRanch) { isStatic = true };
            troncs.transform.SetParent(groupe, true);
            var carres = new Dictionary<(int, int), GameObject>();
            foreach (var a in arbres)
            {
                var modele = capsules[a.sorte];
                if (!modele) continue;
                var cle = (Mathf.FloorToInt(a.pied.x / 32f), Mathf.FloorToInt(a.pied.z / 32f));
                if (!carres.TryGetValue(cle, out var carre))
                {
                    carres[cle] = carre = new GameObject($"Carre {cle.Item1} {cle.Item2}") { layer = modele.gameObject.layer, isStatic = true };
                    carre.transform.SetParent(troncs.transform, false);
                    carre.transform.position = new Vector3(cle.Item1 * 32f, 0f, cle.Item2 * 32f);
                }
                var c = carre.AddComponent<CapsuleCollider>();
                c.direction = 1;
                c.center = a.pied + Vector3.up * (modele.center.y * a.hauteur) - carre.transform.position;
                c.radius = modele.radius * a.largeur;
                c.height = modele.height * a.hauteur;
                c.sharedMaterial = modele.sharedMaterial;
            }
            return $"forêt : {arbres.Count} sapins sur le terrain, sauf la clairière, l'allée et la vue sur la ville.";
        }

        // ───── 3. Le déménagement ─────

        static string DemenagerPetitRanch(UnityEngine.SceneManagement.Scene scene, Transform lieux, Transform maison, ZoneRanch zone, Transform poulailler, Transform john,
                                          GameObject modeleRemorque, Func<Vector2, float> sol)
        {
            Vector3 Pose(Vector2 p, float dessus = 0f) => new Vector3(p.x, sol(p) + dessus, p.y);
            var racines = scene.GetRootGameObjects();

            // Ce qui part : l'emplacement de la maison, la maison (PC, lit), la zone de son PC, le poulailler, la source.
            Vector3 ancienneMaison = maison.position;
            var emplacement = lieux.Find(NomEmplacementMaison);
            foreach (var t in new[] { emplacement, maison }) if (t) t.SetPositionAndRotation(Pose(PlaceCabane), Quaternion.identity);   // (la porte vers la route)
            zone.transform.SetPositionAndRotation(Pose(TerrainRanch.center), Quaternion.identity);
            Regler(zone, "taille", p => p.vector2Value = TerrainRanch.size);
            poulailler.SetPositionAndRotation(Pose(PlacePoulailler), Quaternion.Euler(0f, 270f, 0f));
            var source = racines.Where(o => o.name == "Source").OrderBy(o => (o.transform.position - ancienneMaison).sqrMagnitude).FirstOrDefault();
            bool laSource = source && (source.transform.position - ancienneMaison).magnitude < 40f;
            if (laSource) source.transform.position = Pose(PlaceSource);

            // Ce qui reste là-bas est éteint, pas supprimé.
            int eteints = 0;
            void Eteindre(GameObject o) { if (o && o.activeSelf) { o.SetActive(false); eteints++; } }
            foreach (string nom in new[] { "Piquets Ton terrain", "Cloture du terrain", "Portail du terrain", "Chemin d'entrée du terrain" }) Eteindre(lieux.Find(nom)?.gameObject);
            foreach (var z in Object.FindObjectsByType<ZoneRanch>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (z != zone && z.name == zone.name) Eteindre(z.gameObject);

            // John devant sa cabane, au début du jeu comme après le tutoriel ; son pick-up prêt à partir, une remorque derrière.
            var versLaCabane = Quaternion.Euler(0f, 180f, 0f);
            john.SetPositionAndRotation(Pose(PlaceJohn, 0.1f), versLaCabane);
            var arrivee = racines.FirstOrDefault(o => o.name == ArriveeApresTutoriel.NomRepere);
            if (arrivee) arrivee.transform.SetPositionAndRotation(Pose(PlaceJohn), versLaCabane);
            var sens = new Vector3(SensPickUp.x, 0f, SensPickUp.y).normalized;
            Physics.SyncTransforms();
            PoserPickUpJoueurA(Pose(PlacePickUp), Quaternion.LookRotation(sens), "devant la cabane");
            // (sol refait plus tard : la remorque déjà offerte est remise à sa place, pas une deuxième)
            var offerte = Object.FindAnyObjectByType<VehiculeOffert>(FindObjectsInactive.Include);
            var remorque = offerte ? offerte.gameObject : (GameObject)PrefabUtility.InstantiatePrefab(modeleRemorque, scene);
            remorque.name = "Remorque";   // (le nom du modèle vendu chez Beckwood Trucks : la sauvegarde la recrée d'après lui)
            remorque.transform.SetPositionAndRotation(Pose(PlacePickUp - new Vector2(sens.x, sens.z) * 7.5f, 0.04f), Quaternion.LookRotation(sens));
            if (!offerte) remorque.AddComponent<VehiculeOffert>();
            return $"déménagement : cabane (PC, lit), poulailler{(laSource ? ", source" : " (source PAS trouvée)")}, propriété de {TerrainRanch.width:0} × {TerrainRanch.height:0} m, " +
                   $"John, son pick-up et une remorque ; {eteints} objets de l'ancien petit ranch éteints.";
        }

        // ───── 4. Plus de terrain à vendre ─────

        static string RetirerTerrainsAVendre()
        {
            var noms = new List<string>();
            foreach (var t in Object.FindObjectsByType<TerrainAVendre>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                t.gameObject.SetActive(false);
                noms.Add(t.nomTerrain);
            }
            return noms.Count > 0 ? $"plus à vendre, pancarte éteinte : {string.Join(", ", noms)}." : "plus aucun terrain à vendre.";
        }
    }
}

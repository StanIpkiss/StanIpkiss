using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Essai du 2026-11-06 : la vallée de l'ouest habillée d'après la référence de Benjamin : deux ranchs voisins déjà bâtis, des prés
    // fermés par des clôtures à lisses qui suivent le terrain, des bêtes et des rochers de granit. Tout est sous « Décor de la vallée »,
    // marqué statique ; les clôtures sont un seul maillage. (Les arbres de la vallée : PeuplementArbres.cs, depuis le 2026-11-08.)
    public static partial class ConstructeurScene
    {
        const string NomDecorVallee = "Décor de la vallée", BaseSolPrairie = "Relief-finition-prairie.bin";

        // Les cours des ranchs bâtis (plan : x, y, largeur, profondeur) : presque plates, sans arbres.
        static readonly (float x, float y, float largeur, float profondeur)[] CoursVallee =
        {
            // (2026-11-08, haut plateau de l'ouest : le Ranch de la vallée, en (-70, 95) sur le futur flanc, monte au milieu du plateau ; le petit ranch du
            // nord-est, en (-75, -150), est retiré.)
            // (x, y : le COIN nord-ouest. Lot 2 du 2026-11-08 : la cour du Ranch de la vallée, posée en (-210, -80) comme si c'était son centre, ne
            // contenait qu'un bâtiment sur 5 et débordait sur le Ranch du col ; elle les contient maintenant tous.)
            (-255f, -110f, 95f, 60f), (215f, 138f, 62f, 48f), (-310f, 130f, 110f, 80f), (-400f, -140f, 75f, 55f),
        };

        // Les bâtiments (prefab, plan x, y, angle). Le Ranch de la vallée reprend la référence : grande maison, grange rouge, silo,
        // éolienne et remise.
        static readonly (string modele, float x, float y, float angle)[] BatimentsVallee =
        {
            // le Ranch de la vallée, dans sa nouvelle cour (2026-11-08 : il était autour de (-70, 95))
            ("GrandeMaison", -225f, -58f, 180f), ("GrangeRouge", -183f, -98f, 270f), ("SiloFerme", -170f, -78f, 0f), ("Eolienne", -247f, -100f, 0f), ("Remise", -250f, -60f, 90f),
            ("MaisonRanch", 235f, 165f, 0f), ("GrangeDelavee", 258f, 150f, 270f), ("SiloFerme", 228f, 145f, 0f),
            ("GrandeMaison", -270f, 175f, 0f), ("GrangeRouge", -235f, 150f, 270f), ("Eolienne", -300f, 145f, 0f), ("SiloFerme", -220f, 170f, 0f), ("Remise", -290f, 195f, 90f),
            ("MaisonRanch", -365f, -105f, 180f), ("GrangeRouge", -345f, -125f, 270f), ("SiloFerme", -385f, -125f, 0f),
        };

        // Les prés fermés (plan : contour, bête).
        static readonly (string bete, Vector2[] contour)[] PresVallee =
        {
            // le pré du Ranch de la vallée, au sud de sa cour, avec son étang (2026-11-08 : monté sur le plateau)
            ("ChevalDecor", new[]
            {
                new Vector2(-255, -38), new Vector2(-165, -38), new Vector2(-162, 0), new Vector2(-168, 30), new Vector2(-255, 30), new Vector2(-255, -38),
            }),
            // le pré à vaches de la ferme de l'est (lot 2 du 2026-11-08 : il enfermait 97 % de la cour, maison, grange et silo, sans porte ; il est
            // maintenant au sud de la cour, autour de l'étang)
            ("VacheDecor", new[]
            {
                new Vector2(218, 192), new Vector2(285, 186), new Vector2(296, 230), new Vector2(282, 262), new Vector2(240, 262), new Vector2(220, 240), new Vector2(218, 192),
            }),
            // le grand pré du sud (2026-11-08 : son bord est recule de 35 à 45 m, il descendait le flanc du haut plateau : une clôture sur une paroi de 626 %)
            ("ChevalDecor", new[]
            {
                new Vector2(-400, 70), new Vector2(-250, 52), new Vector2(-165, 85), new Vector2(-160, 190), new Vector2(-190, 245), new Vector2(-300, 256),
                new Vector2(-395, 240), new Vector2(-412, 150), new Vector2(-400, 70),
            }),
            // le pré à vaches du nord-ouest (lot 2 du 2026-11-08 : il contenait toute la cour (-400, -140) et l'allée le traversait sur 84 m ; il garde
            // sa partie ouest, avec l'étang)
            ("VacheDecor", new[]
            {
                new Vector2(-470, -170), new Vector2(-405, -180), new Vector2(-405, -75), new Vector2(-450, -70), new Vector2(-470, -170),
            }),
            ("VacheDecor", new[]
            {
                new Vector2(165, 425), new Vector2(240, 430), new Vector2(272, 470), new Vector2(220, 478), new Vector2(180, 460), new Vector2(165, 425),
            }),
        };

        // Les amas de granit (plan).
        static readonly Vector2[] RochersVallee =
        {
            new Vector2(240, 120), new Vector2(190, 395), new Vector2(240, 480), new Vector2(120, 395), new Vector2(60, 170),
            new Vector2(-470, 0), new Vector2(-400, -30), new Vector2(-300, 20), new Vector2(-520, -160), new Vector2(-430, -225), new Vector2(90, -120), new Vector2(130, -40), new Vector2(-30, 40),
        };

        static bool DansContour(Vector2 p, Vector2[] contour)
        {
            bool dedans = false;
            for (int i = 0, j = contour.Length - 1; i < contour.Length; j = i++)
                if ((contour[i].y > p.y) != (contour[j].y > p.y) && p.x < (contour[j].x - contour[i].x) * (p.y - contour[i].y) / (contour[j].y - contour[i].y) + contour[i].x)
                    dedans = !dedans;
            return dedans;
        }

        // Les clôtures : poteaux et trois lisses, en un seul maillage. Elles s'interrompent aux chemins et aux routes.
        static void ConstruireClotures(Terrain terrain, Transform parent, List<List<Vector2>> voies)
        {
            var sommets = new List<Vector3>();
            var triangles = new List<int>();
            float yTerrain = terrain.transform.position.y;
            void Boite(Vector3 a, Vector3 b, float demiLargeur, float demiHauteur)
            {
                Vector3 axe = b - a, cote = Vector3.Cross(Vector3.up, axe).normalized * demiLargeur, haut = Vector3.up * demiHauteur;
                if (axe.x == 0f && axe.z == 0f) { cote = Vector3.right * demiLargeur; haut = Vector3.forward * demiHauteur; }
                int i = sommets.Count;
                foreach (var p in new[] { a, b })
                {
                    sommets.Add(p - cote - haut);
                    sommets.Add(p + cote - haut);
                    sommets.Add(p + cote + haut);
                    sommets.Add(p - cote + haut);
                }
                for (int f = 0; f < 4; f++)
                {
                    int g = (f + 1) % 4;
                    triangles.AddRange(new[] { i + f, i + 4 + f, i + g, i + g, i + 4 + f, i + 4 + g });
                }
            }
            bool SurVoie(Vector2 p)
            {
                foreach (var axe in voies)
                    for (int k = 0; k < axe.Count; k += 2)
                        if ((axe[k] - p).sqrMagnitude < 36f) return true;
                return false;
            }
            Vector3 Pose(Vector2 plan)
            {
                Vector3 p = Plan(plan.x, plan.y);
                p.y = terrain.SampleHeight(p) + yTerrain;
                return p;
            }
            void Cloturer(List<Vector2> axe, Vector2[] portes)
            {
                const int pasPoteau = 3;       // Tous les 6 m environ.
                for (int k = 0; k + pasPoteau < axe.Count; k += pasPoteau)
                {
                    if (SurVoie(axe[k]) || SurVoie(axe[k + pasPoteau])) continue;
                    if (SurUneRouteKit(Plan(axe[k].x, axe[k].y)) || SurUneRouteKit(Plan(axe[k + pasPoteau].x, axe[k + pasPoteau].y))) continue;
                    bool porte = false;
                    foreach (var q in portes) porte |= (axe[k] - q).sqrMagnitude < 49f;
                    if (porte) continue;
                    Vector3 a = Pose(axe[k]), b = Pose(axe[k + pasPoteau]);
                    Boite(a, a + Vector3.up * 1.5f, 0.09f, 0.09f);
                    foreach (float h in new[] { 0.55f, 0.95f, 1.35f }) Boite(a + Vector3.up * h, b + Vector3.up * h, 0.035f, 0.06f);
                }
            }
            foreach (var (_, contour) in PresVallee) Cloturer(AxeVoieSud(contour), new Vector2[0]);
            // Les terrains à vendre, et le grand ranch du sud : des côtés droits, une entrée au milieu du côté de la pancarte.
            void Rectangle(float x, float y, float l, float p, Vector2 porte)
            {
                var axe = new List<Vector2>();
                var coins = new[] { new Vector2(x, y), new Vector2(x + l, y), new Vector2(x + l, y + p), new Vector2(x, y + p), new Vector2(x, y) };
                for (int c = 0; c < 4; c++)
                {
                    int morceaux = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(coins[c], coins[c + 1]) / 2f));
                    for (int m = 0; m < morceaux; m++) axe.Add(Vector2.Lerp(coins[c], coins[c + 1], m / (float)morceaux));
                }
                axe.Add(coins[0]);
                Cloturer(axe, new[] { porte });
            }
            foreach (var (_, x, y, l, p) in GrandsTerrainsOuest) Rectangle(x, y, l, p, new Vector2(x + l / 2f, y + p));
            // (le Grand ranch du sud est LE ranch du joueur depuis le 2026-12-29 : sa clôture est la blanche, RanchDuJoueur)
            // Les petits terrains à vendre de toute la carte : l'entrée est à leur pancarte.
            foreach (var lieu in TerrainsAVendreCarte)
            {
                if (lieu.nom == "Terrain G") continue;
                var coin = lieu.CentrePlan - lieu.Taille / 2f;
                var pancarte = parent.parent ? parent.parent.Find("À vendre " + lieu.nom) : null;
                var porte = lieu.CentrePlan;
                if (pancarte) porte = new Vector2(pancarte.position.x + DemiPlan, DemiPlan - pancarte.position.z);
                Rectangle(coin.x, coin.y, lieu.Taille.x, lieu.Taille.y, porte);
            }
            var maillage = new Mesh { name = "Clôtures de la vallée", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            maillage.SetVertices(sommets);
            maillage.SetTriangles(triangles, 0);
            maillage.RecalculateNormals();
            maillage.RecalculateBounds();
            var objet = new GameObject("Clôtures");
            objet.transform.SetParent(parent, true);
            objet.AddComponent<MeshFilter>().sharedMesh = maillage;
            objet.AddComponent<MeshRenderer>().sharedMaterial = MateriauExistant("BoisRatelier", new Color(0.55f, 0.38f, 0.22f));
        }

        static void PoserDecorVallee(Terrain terrain, Transform lieux, List<List<Vector2>> voies)
        {
            var ancien = lieux.Find(NomDecorVallee);
            if (ancien) Object.DestroyImmediate(ancien.gameObject);
            if (voies == null)
            {
                var cachees = lieux.Find("Piquets Grand ranch");
                if (cachees) cachees.gameObject.SetActive(true);
                return;
            }

            var groupe = new GameObject(NomDecorVallee).transform;
            groupe.SetParent(lieux, true);
            float yTerrain = terrain.transform.position.y;
            var donnees = terrain.terrainData;
            Vector3 origine = terrain.transform.position;
            var hasard = new System.Random(2026);
            float Hasard() => (float)hasard.NextDouble();
            Vector3 Pose(float px, float py)
            {
                Vector3 p = Plan(px, py);
                p.y = terrain.SampleHeight(p) + yTerrain;
                return p;
            }
            GameObject Poser(GameObject prefab, Vector3 position, float angle, float echelle)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(prefab, groupe);
                objet.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, angle, 0f));
                objet.transform.localScale *= echelle;
                return objet;
            }

            foreach (var (modele, x, y, angle) in BatimentsVallee)
            {
                var prefab = TrouverPrefab(modele);
                if (!prefab)
                {
                    Debug.LogWarning($"Ranch : prefab {modele} introuvable pour la vallée.");
                    continue;
                }
                var batiment = Poser(prefab, Pose(x, y), angle, 1f);
                // Une maison de voisin n'a pas le PC de gestion du joueur (2026-11-08 : celui du prefab MaisonRanch, sans ses références d'interface,
                // plantait au démarrage du jeu : NullReferenceException dans PosteDeGestion.Awake).
                foreach (var poste in batiment.GetComponentsInChildren<PosteDeGestion>(true)) poste.gameObject.SetActive(false);
            }
            ConstruireClotures(terrain, groupe, voies);

            bool SurVoie(float px, float py, float marge)
            {
                var p = new Vector2(px, py);
                foreach (var axe in voies)
                    for (int k = 0; k < axe.Count; k += 3)
                        if ((axe[k] - p).sqrMagnitude < marge * marge) return true;
                return false;
            }
            bool Pente(float px, float py, float degres)
            {
                Vector3 p = Plan(px, py);
                return donnees.GetSteepness((p.x - origine.x) / donnees.size.x, (p.z - origine.z) / donnees.size.z) > degres;
            }

            // Les bêtes, dans leurs prés.
            foreach (var (bete, contour) in PresVallee)
            {
                var prefab = TrouverPrefab(bete);
                if (!prefab) continue;
                float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
                foreach (var p in contour) { x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
                for (int k = 0, poses = 0; k < 200 && poses < 9; k++)
                {
                    float px = Mathf.Lerp(x0, x1, Hasard()), py = Mathf.Lerp(y0, y1, Hasard());
                    if (!DansContour(new Vector2(px, py), contour) || DansLesCours(px, py) || Pente(px, py, 20f)) continue;
                    Poser(prefab, Pose(px, py), Hasard() * 360f, 1f);
                    poses++;
                }
            }

            // Les rochers de granit, en amas.
            var rocher = TrouverPrefab("Rocher");
            if (rocher)
                foreach (var c in RochersVallee)
                    for (int k = 0; k < 16; k++)
                    {
                        float angle = Hasard() * Mathf.PI * 2f, r = 4f + Hasard() * 34f, px = c.x + Mathf.Cos(angle) * r, py = c.y + Mathf.Sin(angle) * r;
                        if (SurVoie(px, py, 6f) || !DansLeVallon(px, py)) continue;
                        Poser(rocher, Pose(px, py) - Vector3.up * 0.4f, Hasard() * 360f, 2f + Hasard() * Hasard() * 7f);
                    }

            // (2026-11-08, lot 3 de la carte pour la production : les « plaques » de pins (au plus 1000 arbres en pointillé, ~20 par hectare, plantés
            // avant que les routes et les retouches ne bougent le sol) et la couronne de 14 arbres autour de chaque étang sont retirées. Les arbres de la
            // vallée sont maintenant plantés en vrais peuplements, sur le relief final, par PeuplerArbres (PeuplementArbres.cs), appelée à la fin de
            // « Refaire les montagnes » et de « Tout refaire » : bosquets et forêts, arcs autour des étangs, brise-vent au nord-ouest des cours.)
            RendreStatique(groupe);
            // La clôture remplace les piquets du grand ranch du sud.
            var piquets = lieux.Find("Piquets Grand ranch");
            if (piquets) piquets.gameObject.SetActive(false);
        }

        static bool DansLesCours(float px, float py)
        {
            foreach (var (x, y, l, p) in CoursVallee)
                if (px > x - 4f && px < x + l + 4f && py > y - 4f && py < y + p + 4f) return true;
            return false;
        }

        // Dans la zone jouable, sur la prairie (pas sur le massif de la ville ni au bord du fleuve).
        static bool DansLeVallon(float px, float py)
        {
            Vector2 s = PlanVersScene(new Vector2(px, py));
            if (HorsZoneFinale(s.x, s.y) > -2f || DistanceRouteVallee(new Vector2(px, py)) < 9f) return false;
            foreach (var lieu in TousLesLieux) if (lieu.Distance(s.x, s.y) < 4f) return false;
            return DistancePolyligne(new Vector2(px, py), FleuveCarte) > 22f;
        }

        // La distance à la route goudronnée la plus proche (plan).
        static float DistanceRouteVallee(Vector2 p)
        {
            float d = float.MaxValue;
            foreach (var trace in RoutesCarte) d = Mathf.Min(d, DistancePolyligne(p, trace));
            return d;
        }

        // L'herbe dorée et verte sur toute la prairie : elle efface aussi les anciens petits chemins droits.
        static void PeindrePrairie(TerrainData donnees, Vector3 origine, float[,] hauteurs)
        {
            var noms = donnees.terrainLayers;
            int herbe = -1, seche = -1, roche = -1;
            for (int l = 0; l < noms.Length; l++)
            {
                if (!noms[l]) continue;
                if (noms[l].name == "Herbe") herbe = l;
                else if (noms[l].name == "HerbeSeche") seche = l;
                else if (noms[l].name == "Roche") roche = l;
            }
            if (herbe < 0 || seche < 0 || roche < 0) return;
            int a = donnees.alphamapResolution, n = hauteurs.GetLength(0), couches = donnees.alphamapLayers;
            float pasA = donnees.size.x / a, pas = donnees.size.x / (n - 1), hMax = donnees.size.y;
            int x0 = 0, x1 = Mathf.Clamp(Mathf.CeilToInt((-110f - origine.x) / pasA), 0, a - 1);
            int y0 = Mathf.Clamp(Mathf.FloorToInt((-140f - origine.z) / pasA), 0, a - 1), y1 = Mathf.Clamp(Mathf.CeilToInt((720f - origine.z) / pasA), 0, a - 1);
            int largeur = x1 - x0 + 1, hauteur = y1 - y0 + 1;
            var cartes = donnees.GetAlphamaps(x0, y0, largeur, hauteur);
            for (int j = 0; j < hauteur; j++)
                for (int i = 0; i < largeur; i++)
                {
                    float x = origine.x + (x0 + i + 0.5f) * pasA, z = origine.z + (y0 + j + 0.5f) * pasA, px = x + DemiPlan, py = DemiPlan - z;
                    float part = Lisse((285f - px) / 15f) * Lisse((530f - py) / 20f) * (1f - Lisse(HorsZoneFinale(x, z) / 60f));
                    if (part <= 0f) continue;
                    // (Lot 2 du 2026-11-08 : la prairie épargnait 5 à 17 m autour de chaque lieu, terrain G caché compris : les anciennes pistes de
                    // la toute première carte y restaient peintes, en étoile autour des maisons, de l'agence et dans le Ranch de la prairie. Elle
                    // va maintenant jusqu'à 1 m des lieux, et le terrain G, caché, ne compte plus.)
                    float dLieu = float.MaxValue;
                    foreach (var lieu in TousLesLieux)
                        if (lieu.nom != "Terrain G") dLieu = Mathf.Min(dLieu, lieu.Distance(x, z));
                    part *= Lisse((dLieu - 1f) / 4f);
                    if (part <= 0f) continue;
                    int hi = Mathf.Clamp(Mathf.RoundToInt((x - origine.x) / pas), 1, n - 2), hj = Mathf.Clamp(Mathf.RoundToInt((z - origine.z) / pas), 1, n - 2);
                    float dx = (hauteurs[hj, hi + 1] - hauteurs[hj, hi - 1]) * hMax / (2f * pas), dz = (hauteurs[hj + 1, hi] - hauteurs[hj - 1, hi]) * hMax / (2f * pas);
                    float pierre = Lisse((Mathf.Sqrt(dx * dx + dz * dz) - 0.28f) / 0.18f), dore = Lisse((Mathf.PerlinNoise(x * 0.009f + 4f, z * 0.009f + 9f) - 0.3f) / 0.4f);
                    for (int l = 0; l < couches; l++)
                    {
                        float voulu = l == roche ? pierre : l == seche ? (1f - pierre) * dore : l == herbe ? (1f - pierre) * (1f - dore) : 0f;
                        cartes[j, i, l] = Mathf.Lerp(cartes[j, i, l], voulu, part);
                    }
                }
            donnees.SetAlphamaps(x0, y0, cartes);
        }

        // L'ancienne sauvegarde à part de la prairie : la peinture est gardée en entier par PeindreMontagnes.
        static void OublierSolPrairie()
        {
            string chemin = CheminSauvegardeSud(BaseSolPrairie);
            if (File.Exists(chemin)) File.Delete(chemin);
        }

        // Le terrain G chevauchait le nouveau grand terrain de la prairie : ses piquets et sa pancarte sont cachés. Les piquets des
        // autres terrains à vendre aussi : leurs clôtures les remplacent.
        static void CacherTerrainG(Transform lieux, bool cacher)
        {
            foreach (var t in lieux.GetComponentsInChildren<Transform>(true))
                if (t.name == "À vendre Terrain G" || (t.name.StartsWith("Piquets Terrain ") && t.name.Length == "Piquets Terrain X".Length)) t.gameObject.SetActive(!cacher);
        }
    }
}

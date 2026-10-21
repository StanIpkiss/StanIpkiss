using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Le sud de la carte principale (2026-10-16), comme l'image de référence de Benjamin : derrière la voie ferrée, une
    // vallée de forêt de pins traversée par un fleuve, avec des clairières ; une route le passe sur un pont jusqu'au ranch
    // du fleuve ; des bêtes sauvages (des hardes de cerfs et de wapitis qui fuient, des taureaux sauvages à attraper au
    // lasso). Le désert ne reste que dans le coin du sud-ouest. La carte est agrandie au sud (deux rectangles ajoutés au
    // carré du milieu, voir HorsZone).
    // Le fleuve est creusé dans le relief après les routes (ReliefCarte), son eau est une bande posée à son niveau.
    public static partial class ConstructeurScene
    {
        // Le coin du sud-est, dans la scène : de x 30 à 360, de z -200 à -660 ; et la bande du sud-ouest : de x -360 à 130,
        // de z -200 à -500. Ils chevauchent le carré du milieu (et l'un l'autre) pour que leurs bords se raccordent sans
        // encoche.
        static readonly Vector2 CentreCoinSudEst = new Vector2(195f, -430f), DemiCoinSudEst = new Vector2(165f, 230f);
        static readonly Vector2 CentreCoinSudOuest = new Vector2(-115f, -350f), DemiCoinSudOuest = new Vector2(245f, 150f);

        // L'axe du fleuve (coordonnées du plan), d'amont en aval, d'après le plan de Benjamin (2026-10-16) : il sort d'une
        // gorge dans les montagnes de l'est, traverse la forêt du sud-est, passe au sud du domaine des Reed et à ~120 m
        // sous la zone industrielle (pont de la route du ranch), puis remonte vers le nord-ouest entre la prairie de
        // l'ouest et le désert (pont de la route du désert) et repart dans une gorge des montagnes de l'ouest. Les deux
        // bouts sont dans les montagnes. Les x vont en décroissant (YFleuve en dépend).
        static readonly Vector2[] FleuveCarte =
        {
            new Vector2(930, 840), new Vector2(820, 830), new Vector2(728, 812), new Vector2(631, 759), new Vector2(554, 727),
            new Vector2(463, 717), new Vector2(386, 685), new Vector2(308, 654), new Vector2(231, 601), new Vector2(208, 564),
            new Vector2(166, 516), new Vector2(82, 432), new Vector2(4, 358), new Vector2(-80, 316),
        };

        // Le y (plan) du fleuve à ce x (plan), entre deux points de son axe (aux bouts : celui du bout).
        static float YFleuve(float px)
        {
            if (px >= FleuveCarte[0].x) return FleuveCarte[0].y;
            for (int k = 0; k < FleuveCarte.Length - 1; k++)
            {
                Vector2 a = FleuveCarte[k], b = FleuveCarte[k + 1];
                if (px <= a.x && px >= b.x) return Mathf.Lerp(a.y, b.y, (a.x - px) / Mathf.Max(0.01f, a.x - b.x));
            }
            return FleuveCarte[FleuveCarte.Length - 1].y;
        }

        // Le désert : au sud-ouest du fleuve (à partir de sa rive), à l'ouest d'une limite qui descend de x 340 (au fleuve)
        // vers x 370 (au sud) ; il continue sur les montagnes de l'ouest et du sud. De 0 à 1, en coordonnées de la scène.
        static float PartDesert(float x, float z)
        {
            float px = x + DemiPlan, py = DemiPlan - z;
            float sud = Lisse((py - YFleuve(px) - 8f) / 30f);
            if (sud <= 0f) return 0f;
            float limite = 340f + (py - 650f) * 0.12f;
            return sud * Lisse((limite - px) / 45f);
        }
        // Demi-largeur de l'eau (m), profondeur au milieu, niveau de l'eau en amont et en aval (au-dessus du fond de la
        // vallée), pente des rives (m de haut par m), et jusqu'où le lit et ses rives entament le relief. Au-delà de
        // RivesRaides m de l'eau, les rives se redressent de plus en plus (RedressementRives) : à PorteeFleuve, elles
        // dépassent les montagnes, donc la rive rejoint toujours le relief avant la limite (pas de mur où elle s'arrête).
        const float DemiLargeurFleuve = 10f, ProfondeurFleuve = 2.2f, NiveauFleuveAmont = 0.5f, NiveauFleuveAval = -3f,
            PenteRives = 0.85f, PorteeFleuve = 170f, RivesRaides = 50f, RedressementRives = 0.012f;
        const float LongueurPont = 40f;

        // Les clairières de la forêt du fleuve (plan : centre, rayon) : pas d'arbres, les bêtes sauvages y paissent.
        static readonly (float x, float y, float rayon)[] ClairieresCarte =
        {
            (690, 930, 30), (520, 1030, 26), (700, 1020, 34), (620, 985, 24), (470, 880, 24), (660, 830, 18), (400, 640, 22),
        };

        // De 0 à 1 en allant vers le sud : la forêt du fleuve commence juste derrière la voie ferrée (z -195 dans la
        // scène, pleine à z -260), partout sauf dans le désert.
        static float PartForetFleuve(float x, float z) => Lisse((-z - 195f) / 65f) * (1f - PartDesert(x, z));

        static bool DansUneClairiere(float x, float z)
        {
            foreach (var (px, py, rayon) in ClairieresCarte)
            {
                Vector2 c = PlanVersScene(new Vector2(px, py));
                if ((new Vector2(x, z) - c).sqrMagnitude < rayon * rayon) return true;
            }
            return false;
        }

        // ───── Le lit du fleuve ─────

        // L'axe du fleuve dans la scène, un point tous les 2 m, avec sa part du parcours (0 en amont, 1 en aval).
        static List<(Vector2 point, float part)> AxeFleuve()
        {
            var points = new List<Vector2>();
            for (int k = 0; k < FleuveCarte.Length - 1; k++)
            {
                Vector2 a = PlanVersScene(FleuveCarte[k]), b = PlanVersScene(FleuveCarte[k + 1]);
                int morceaux = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 2f));
                for (int s = 0; s < morceaux; s++) points.Add(Vector2.Lerp(a, b, s / (float)morceaux));
            }
            points.Add(PlanVersScene(FleuveCarte[FleuveCarte.Length - 1]));
            float total = 0f;
            for (int k = 1; k < points.Count; k++) total += Vector2.Distance(points[k - 1], points[k]);
            var axe = new List<(Vector2, float)>();
            float parcouru = 0f;
            for (int k = 0; k < points.Count; k++)
            {
                if (k > 0) parcouru += Vector2.Distance(points[k - 1], points[k]);
                axe.Add((points[k], total > 0f ? parcouru / total : 0f));
            }
            return axe;
        }

        static float NiveauFleuve(float part) => Mathf.Lerp(NiveauFleuveAmont, NiveauFleuveAval, part);

        // Creuse le lit (un creux arrondi sous l'eau) et ses rives (une pente régulière qui entame tout ce qui est plus
        // haut : les collines, la pente du bord et les montagnes deviennent des gorges). Les terres plus basses que l'eau
        // le long du lit sont relevées juste au-dessus (l'eau ne déborde pas). Rend la distance de chaque point à l'axe
        // et le niveau de l'eau en face.
        static void CreuserFleuve(float[,] hauteurs, out float[,] distances, out float[,] niveaux)
        {
            int n = ResolutionRelief;
            float pas = PasRelief, debut = -TailleRelief / 2f;
            distances = new float[n, n];
            niveaux = new float[n, n];
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                    distances[j, i] = float.MaxValue;

            var axe = AxeFleuve();
            for (int k = 0; k < axe.Count - 1; k++)
            {
                Vector2 a = axe[k].point, b = axe[k + 1].point, ab = b - a;
                float l2 = Mathf.Max(ab.sqrMagnitude, 1e-6f);
                int i0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, b.x) - PorteeFleuve - debut) / pas));
                int i1 = Mathf.Min(n - 1, Mathf.CeilToInt((Mathf.Max(a.x, b.x) + PorteeFleuve - debut) / pas));
                int j0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, b.y) - PorteeFleuve - debut) / pas));
                int j1 = Mathf.Min(n - 1, Mathf.CeilToInt((Mathf.Max(a.y, b.y) + PorteeFleuve - debut) / pas));
                for (int j = j0; j <= j1; j++)
                    for (int i = i0; i <= i1; i++)
                    {
                        var p = new Vector2(debut + i * pas, debut + j * pas);
                        float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                        float d = (a + ab * t - p).magnitude;
                        if (d >= distances[j, i]) continue;
                        distances[j, i] = d;
                        niveaux[j, i] = NiveauFleuve(Mathf.Lerp(axe[k].part, axe[k + 1].part, t));
                    }
            }

            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float d = distances[j, i];
                    if (d >= PorteeFleuve) continue;
                    float niveau = niveaux[j, i];
                    float r = d / DemiLargeurFleuve, raide = Mathf.Max(0f, d - RivesRaides);
                    float cible = d < DemiLargeurFleuve
                        ? niveau - ProfondeurFleuve * (1f - r * r)
                        : niveau + 0.35f + (d - DemiLargeurFleuve) * PenteRives + raide * raide * RedressementRives;
                    if (hauteurs[j, i] > cible) hauteurs[j, i] = cible;
                    else if (d >= DemiLargeurFleuve && d < DemiLargeurFleuve + 6f && hauteurs[j, i] < niveau + 0.35f)
                        hauteurs[j, i] = niveau + 0.35f;
                }
        }

        // ───── L'eau et le pont ─────

        // L'eau du fleuve (une bande à son niveau, un peu plus large que le lit : ses bords passent sous les rives) et
        // le pont de la route du ranch. Le mesh de l'eau est Genere/Carte/Fleuve.asset (refait à chaque construction).
        static Transform PoserFleuve(Terrain terrain)
        {
            var parent = new GameObject("Fleuve").transform;
            var axe = AxeFleuve();
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float demi = DemiLargeurFleuve + 0.8f, parcouru = 0f;
            for (int k = 0; k < axe.Count; k++)
            {
                Vector2 avant = axe[Mathf.Max(0, k - 1)].point, apres = axe[Mathf.Min(axe.Count - 1, k + 1)].point;
                Vector2 direction = (apres - avant).normalized;
                var cote = new Vector2(-direction.y, direction.x) * demi;
                if (k > 0) parcouru += Vector2.Distance(axe[k - 1].point, axe[k].point);
                float y = NiveauFleuve(axe[k].part) - 0.15f;
                Vector2 g = axe[k].point - cote, d = axe[k].point + cote;
                sommets.Add(new Vector3(g.x, y, g.y));
                sommets.Add(new Vector3(d.x, y, d.y));
                uvs.Add(new Vector2(0f, parcouru / 20f));
                uvs.Add(new Vector2(1f, parcouru / 20f));
                if (k == 0) continue;
                int s = sommets.Count - 4;
                triangles.AddRange(new[] { s, s + 2, s + 1, s + 1, s + 2, s + 3 });
            }
            var mesh = new Mesh { name = "Fleuve" };
            mesh.SetVertices(sommets);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            // Deux sens possibles pour les triangles : la face visible doit regarder le ciel.
            mesh.RecalculateNormals();
            if (mesh.normals.Length > 0 && mesh.normals[0].y < 0f)
            {
                for (int t = 0; t < triangles.Count; t += 3) (triangles[t + 1], triangles[t + 2]) = (triangles[t + 2], triangles[t + 1]);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
            }
            mesh.RecalculateBounds();
            string chemin = $"{DossierCarte}/Fleuve.asset";
            var existant = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            if (existant)
            {
                existant.Clear();
                existant.SetVertices(mesh.vertices);
                existant.SetUVs(0, mesh.uv);
                existant.SetTriangles(mesh.triangles, 0);
                existant.RecalculateNormals();
                existant.RecalculateBounds();
                EditorUtility.SetDirty(existant);
                Object.DestroyImmediate(mesh);
                mesh = existant;
            }
            else AssetDatabase.CreateAsset(mesh, chemin);
            var eau = new GameObject("Eau", typeof(MeshFilter), typeof(MeshRenderer));
            eau.transform.SetParent(parent, false);
            eau.GetComponent<MeshFilter>().sharedMesh = mesh;
            var rendu = eau.GetComponent<MeshRenderer>();
            rendu.sharedMaterial = MateriauEauFleuve();
            rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Les ponts (celui de la route du ranch, celui de la route du désert) : chacun posé sur les deux bouts de sa
            // route, à leur hauteur (le tablier suit la pente de l'un à l'autre).
            Vector3 Sol(Vector2 plan)
            {
                var p = Plan(plan.x, plan.y);
                p.y = terrain.SampleHeight(p) + terrain.transform.position.y + 0.06f;
                return p;
            }
            foreach (var (bout1, bout2) in new[] { (PontFleuveNord, PontFleuveSud), (PontDesertNord, PontDesertSud) })
            {
                Vector3 a = Sol(bout1), b = Sol(bout2);
                var pont = InstancierPrefab("Pont", ConstruireModelePont, (a + b) / 2f, Quaternion.LookRotation(b - a), DossierVille);
                pont.SetParent(parent, true);
            }
            return parent;
        }

        // Le matériau de l'eau : sombre et très lisse (le ciel s'y reflète). Créé une fois, puis le tien.
        static Material MateriauEauFleuve()
        {
            bool nouveau = !AssetDatabase.LoadAssetAtPath<Material>($"{DossierMateriaux}/EauFleuve.mat");
            var eau = MateriauExistant("EauFleuve", new Color(0.12f, 0.29f, 0.32f));
            if (nouveau && eau.HasProperty("_Smoothness"))
            {
                eau.SetFloat("_Smoothness", 0.93f);
                EditorUtility.SetDirty(eau);
            }
            return eau;
        }

        // Un pont en béton de LongueurPont m (le long de +Z), la chaussée au niveau du pivot : tablier, parapets, deux
        // poutres et deux piles qui descendent dans le lit.
        static Transform ConstruireModelePont()
        {
            var r = new GameObject("Pont").transform;
            var beton = MateriauExistant("BetonPont", new Color(0.62f, 0.6f, 0.57f));
            var asphalte = MateriauExistant("AsphalteVille", new Color(0.19f, 0.19f, 0.2f));
            Bloc(PrimitiveType.Cube, "Tablier", r, new Vector3(0f, -0.35f, 0f), new Vector3(9.6f, 0.7f, LongueurPont), beton);
            Bloc(PrimitiveType.Cube, "Chaussee", r, new Vector3(0f, 0.01f, 0f), new Vector3(8f, 0.02f, LongueurPont), asphalte, false);
            foreach (float x in new[] { -4.6f, 4.6f })
            {
                Bloc(PrimitiveType.Cube, "Parapet", r, new Vector3(x, 0.45f, 0f), new Vector3(0.35f, 0.9f, LongueurPont), beton);
                Bloc(PrimitiveType.Cube, "Poutre", r, new Vector3(x * 0.65f, -1.1f, 0f), new Vector3(0.6f, 0.9f, LongueurPont - 1f), beton, false);
            }
            foreach (float z in new[] { -8f, 8f })
                Bloc(PrimitiveType.Cube, "Pile", r, new Vector3(0f, -4.6f, z), new Vector3(6.5f, 7.6f, 1.2f), beton);
            return r;
        }

        // ───── Le ranch du fleuve ─────

        // Une petite ferme habitée, de l'autre côté du pont : la maison, une grange rouge, une éolienne, quelques vaches.
        static void ConstruireRanchFleuve(Transform parent)
        {
            var lieu = RanchFleuveCarte;
            Vector3 c = lieu.Centre;
            Vector3 versRoute = PointDeVoieLePlusProche(c) - c;
            versRoute.y = 0f;
            Vector3 d = versRoute.sqrMagnitude > 0.01f ? versRoute.normalized : Vector3.forward;
            Vector3 droite = Vector3.Cross(Vector3.up, d);
            Quaternion face = Quaternion.LookRotation(d);
            var racine = new GameObject(lieu.nom).transform;
            racine.SetParent(parent, false);
            racine.position = c;

            InstancierPrefab("MaisonHabitant", ConstruireModeleMaisonHabitant, c + d * 8f - droite * 14f, face, DossierVille).SetParent(racine, true);
            InstancierPrefab("GrangeRouge", ConstruireModeleGrangeRouge, c - d * 4f + droite * 14f, face * Quaternion.Euler(0f, -90f, 0f), DossierFerme)
                .SetParent(racine, true);
            InstancierPrefab("Eolienne", ConstruireModeleEolienne, c - d * 15f - droite * 6f, face, DossierFerme).SetParent(racine, true);
            var vache = PrefabModele("VacheDecor", ConstruireModeleVache, "Decor");
            var hasard = new System.Random(1902);
            for (int i = 0; i < 4; i++)
            {
                var objet = (GameObject)PrefabUtility.InstantiatePrefab(vache, racine);
                Vector3 place = c - d * (12f + (float)hasard.NextDouble() * 8f) + droite * (6f + (float)hasard.NextDouble() * 12f);
                objet.transform.SetPositionAndRotation(new Vector3(place.x, lieu.hauteur, place.z), Quaternion.Euler(0f, (float)hasard.NextDouble() * 360f, 0f));
            }
        }

        // ───── Les bêtes sauvages ─────

        // Des hardes de cerfs (un cerf et ses biches) et de wapitis (un mâle et des femelles plus grandes) dans les
        // clairières, et des taureaux sauvages (TaureauNoir, BeteSauvage cochée) dans la clairière à l'ouest du ranch.
        static void PoserFaune(Terrain terrain)
        {
            var parent = new GameObject("Faune").transform;
            var cerf = PrefabCervide("Cerf");
            var biche = PrefabCervide("Biche");
            var wapiti = PrefabCervide("Wapiti");
            var hasard = new System.Random(77);
            Harde(parent, terrain, hasard, 1, new Vector2(690, 930), 22f, cerf, biche, 4, 1f);
            Harde(parent, terrain, hasard, 2, new Vector2(520, 1030), 18f, cerf, biche, 3, 1f);
            Harde(parent, terrain, hasard, 3, new Vector2(700, 1020), 26f, wapiti, biche, 3, 1.25f);
            Harde(parent, terrain, hasard, 4, new Vector2(470, 880), 18f, cerf, biche, 3, 1f);
            Harde(parent, terrain, hasard, 5, new Vector2(660, 830), 14f, cerf, biche, 2, 1f);
            // Dans le pré entre la voie ferrée et le fleuve, au sud-ouest de la zone industrielle : on les voit de la ville.
            Harde(parent, terrain, hasard, 6, new Vector2(400, 640), 16f, wapiti, biche, 3, 1.25f);

            var taureauNoir = TrouverPrefab(PrefabTaureauNoir);
            if (!taureauNoir) Debug.LogWarning($"Ranch : pas de prefab Animaux/{PrefabTaureauNoir} : pas de taureaux sauvages dans la forêt du fleuve.");
            else
                foreach (var (px, py, angle) in new[] { (612f, 990f, 40f), (628f, 978f, 200f) })
                {
                    var taureau = (GameObject)PrefabUtility.InstantiatePrefab(taureauNoir, parent);
                    taureau.transform.SetPositionAndRotation(AuSolDe(terrain, Plan(px, py)), Quaternion.Euler(0f, angle, 0f));
                    taureau.name = "Taureau sauvage";
                    var sauvage = RendreSauvage(taureau);
                    Regler(sauvage, "nom", p => p.stringValue = "le taureau sauvage");
                    Regler(sauvage, "rayonTerritoire", p => p.floatValue = 22f);
                }
        }

        static void Harde(Transform parent, Terrain terrain, System.Random hasard, int numero, Vector2 centrePlan, float rayon,
            GameObject male, GameObject femelle, int femelles, float echelleFemelles)
        {
            Vector3 centre = AuSolDe(terrain, Plan(centrePlan.x, centrePlan.y));
            for (int i = 0; i <= femelles; i++)
            {
                float angle = (float)hasard.NextDouble() * Mathf.PI * 2f, distance = (float)hasard.NextDouble() * rayon * 0.6f;
                Vector3 place = AuSolDe(terrain, centre + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance);
                var bete = (GameObject)PrefabUtility.InstantiatePrefab(i == 0 ? male : femelle, parent);
                bete.transform.SetPositionAndRotation(place, Quaternion.Euler(0f, (float)hasard.NextDouble() * 360f, 0f));
                if (i > 0 && echelleFemelles != 1f) bete.transform.localScale = Vector3.one * echelleFemelles;
                var cervide = bete.GetComponent<Cervide>();
                Regler(cervide, "harde", p => p.intValue = numero);
                Regler(cervide, "centre", p => p.vector3Value = centre);
                Regler(cervide, "rayon", p => p.floatValue = rayon);
            }
        }

        static Vector3 AuSolDe(Terrain terrain, Vector3 p)
        {
            p.y = terrain.SampleHeight(p) + terrain.transform.position.y;
            return p;
        }
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les routes de la carte principale quand le pack RoadKit n'est pas là (sinon : ConstructeurRoutesKit), posées sur leur
    // tracé (RoutesCarte) : une bande d'asphalte de 8 m qui épouse le
    // relief (déjà aplani le long du tracé), et une ligne jaune discontinue au milieu. Chaque route est un mesh enregistré
    // dans Genere/Carte/Routes (refait à chaque construction). Les rues Oak, Elm et Pine du quartier résidentiel ont leurs
    // propres dalles et trottoirs (ConstructeurQuartiers) ; dans le centre-ville, les rues sont celles de
    // ConstructeurBeckwood (les tracés s'arrêtent à ses bords).
    public static partial class ConstructeurScene
    {
        const float DemiLargeurAsphalte = 4f;

        static Transform PoserRoutes(Terrain terrain)
        {
            // Avec le pack RoadKit dans le projet, les routes sont faites de ses tuiles (ConstructeurRoutesKit) ; sinon,
            // les bandes d'asphalte ci-dessous.
            if (KitRoutesDisponible()) return PoserRoutesKit(terrain);
            var parent = new GameObject("Routes").transform;
            CreerDossier(DossierCarte, "Routes");
            var asphalte = MateriauExistant("AsphalteVille", new Color(0.19f, 0.19f, 0.2f));
            var jaune = MateriauExistant("LigneJaune", new Color(0.95f, 0.75f, 0.12f));
            for (int r = 0; r < RoutesCarte.Length; r++)
            {
                var trace = RoutesCarte[r];
                if (EstRueResidentielle(trace)) continue;
                var axe = AxeDeRoute(trace);
                // Chaque route un peu plus haute que la précédente : là où deux routes se croisent, elles ne se
                // disputent pas l'affichage.
                float dessus = 0.06f + 0.006f * r;
                Poser(parent, $"Route{r + 1}", BandeDeRoute(axe, DemiLargeurAsphalte, dessus, null), asphalte);
                Poser(parent, $"Ligne{r + 1}", BandeDeRoute(axe, 0.06f, dessus + 0.02f, (3f, 7f)), jaune);
            }
            return parent;

            void Poser(Transform groupe, string nom, Mesh mesh, Material materiau)
            {
                string chemin = $"{DossierCarte}/Routes/{nom}.asset";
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
                var objet = new GameObject(nom, typeof(MeshFilter), typeof(MeshRenderer));
                objet.transform.SetParent(groupe, false);
                objet.GetComponent<MeshFilter>().sharedMesh = mesh;
                var rendu = objet.GetComponent<MeshRenderer>();
                rendu.sharedMaterial = materiau;
                rendu.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        // Une rue d'ouest en est du quartier résidentiel (Elm, Pine) : tous ses points sont à la hauteur d'une de ces rues.
        static bool EstRueResidentielle(Vector2[] trace)
        {
            foreach (var point in trace)
            {
                bool surUneRue = false;
                foreach (float rue in RuesResidentielles) if (Mathf.Abs(point.y - rue) < 0.01f) surUneRue = true;
                if (!surUneRue) return false;
            }
            return true;
        }

        // L'axe de la route, un point tous les 2 m (dans la scène ; la hauteur est lue sur le terrain dans BandeDeRoute).
        static List<Vector3> AxeDeRoute(Vector2[] trace)
        {
            var axe = new List<Vector3>();
            for (int k = 0; k < trace.Length - 1; k++)
            {
                Vector2 a = PlanVersScene(trace[k]), b = PlanVersScene(trace[k + 1]);
                int morceaux = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 2f));
                for (int s = 0; s < morceaux; s++)
                {
                    var p = Vector2.Lerp(a, b, s / (float)morceaux);
                    axe.Add(new Vector3(p.x, 0f, p.y));
                }
            }
            var fin = PlanVersScene(trace[trace.Length - 1]);
            axe.Add(new Vector3(fin.x, 0f, fin.y));
            return axe;
        }

        // Une bande de « demiLargeur » de chaque côté de l'axe, à « dessus » m au-dessus du sol (lu sur le terrain à
        // chaque bord, pour suivre les dévers). « tirets » (longueur, pas) : seulement des morceaux, pour une ligne
        // discontinue.
        static Mesh BandeDeRoute(List<Vector3> axe, float demiLargeur, float dessus, (float longueur, float pas)? tirets)
        {
            var terrain = Terrain.activeTerrain ? Terrain.activeTerrain : Object.FindAnyObjectByType<Terrain>();
            Vector3 Sol(Vector3 p)
            {
                p.y = (terrain ? terrain.SampleHeight(p) + terrain.transform.position.y : 0f) + dessus;
                return p;
            }
            var sommets = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float parcouru = 0f;
            for (int k = 0; k < axe.Count; k++)
            {
                Vector3 avant = axe[Mathf.Max(0, k - 1)], apres = axe[Mathf.Min(axe.Count - 1, k + 1)];
                Vector3 direction = (apres - avant);
                direction.y = 0f;
                direction = direction.sqrMagnitude > 1e-6f ? direction.normalized : Vector3.forward;
                var cote = new Vector3(-direction.z, 0f, direction.x) * demiLargeur;
                if (k > 0) parcouru += Vector3.Distance(axe[k - 1], axe[k]);
                sommets.Add(Sol(axe[k] - cote));
                sommets.Add(Sol(axe[k] + cote));
                uvs.Add(new Vector2(0f, parcouru / 4f));
                uvs.Add(new Vector2(1f, parcouru / 4f));
                if (k == 0) continue;
                // Pour une ligne discontinue : seulement les morceaux dans un tiret.
                if (tirets.HasValue && Mathf.Repeat(parcouru, tirets.Value.pas) > tirets.Value.longueur) continue;
                int i = sommets.Count - 4;
                triangles.AddRange(new[] { i, i + 1, i + 2, i + 1, i + 3, i + 2 });
            }
            var mesh = new Mesh { name = "Route" };
            mesh.SetVertices(sommets);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}

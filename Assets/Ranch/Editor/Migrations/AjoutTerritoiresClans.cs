using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Ranch.Editeur
{
    // Les territoires des clans dans la carte ouverte (Docs/Clans.md). Tracés à corriger à la souris dans la vue Scene (TerritoireClanEditeur).
    //  - « Territoires des clans » : pose la racine et un premier tracé par clan si la scène n'en a pas (sinon rien n'est touché) ;
    //  - « Retracer les territoires des Hill » : remplace les zones des Hill (Ctrl+Z les rend).
    // Les Hill (2026-11-12, Benjamin : « ils ont la police, le maire, des commerces, mais pas les résidences ; et le terrain de rodéo ») :
    // une zone par lieu, mesurée sur les VRAIS bâtiments de la scène (leur emprise + une marge), sinon sur le plan du générateur :
    //  - le centre-ville de Beckwood : les commerces de Main Street et 2nd Street, la mairie (CITY HALL), le shérif (SHERIFF), la banque ;
    //  - la route commerciale : motel, supermarché, fast-food, concessionnaire ;
    //  - l'arène de rodéo de la ville ;
    //  - leur domaine.
    // Le quartier résidentiel, les équipements (école, église, sports), la zone industrielle : hors de leur territoire.
    public static partial class ConstructeurScene
    {
        const string RacineTerritoires = "Territoires des clans";
        static readonly Color CouleurHill = new Color(0.96f, 0.79f, 0.32f);

        [OutilRanch("Ranch/Migrations/Territoires des clans (carte ouverte)")]
        public static void AjouterTerritoiresClans()
        {
            if (Object.FindAnyObjectByType<TerritoireClan>(FindObjectsInactive.Include))
            {
                Debug.Log("Ranch : la scène ouverte a déjà des territoires de clans, rien n'est touché.");
                return;
            }
            var racine = new GameObject(RacineTerritoires);
            Undo.RegisterCreatedObjectUndo(racine, "Territoires des clans");
            TracerHill(racine.transform);
            TracerReed(racine.transform);
            TracerFox(racine.transform);
            EditorSceneManager.MarkSceneDirty(racine.scene);
            Selection.activeGameObject = racine;
            Debug.Log("Ranch : territoires des clans posés. Sélectionne un territoire pour corriger son tracé dans la vue Scene, puis enregistre la scène.");
        }

        [OutilRanch("Ranch/Migrations/Retracer les territoires des Hill (carte ouverte)")]
        public static void RetracerTerritoiresHill() => Retracer(Clan.Hill, TracerHill);

        [OutilRanch("Ranch/Migrations/Retracer les territoires des Reed (carte ouverte)")]
        public static void RetracerTerritoiresReed() => Retracer(Clan.Reed, TracerReed);

        [OutilRanch("Ranch/Migrations/Retracer les territoires des Fox (carte ouverte)")]
        public static void RetracerTerritoiresFox() => Retracer(Clan.Fox, TracerFox);

        // Les Fox (2026-11-12, Benjamin : « les Fox, c'est l'immobilier : ils ont toutes les maisons, toutes les résidences, c'est eux qui
        // contrôlent ça ; et le parking juste devant leur bâtiment est à eux aussi ») — sur les vrais bâtiments de la scène ouverte :
        //  - les résidences : tout le quartier résidentiel (ses lots : maison, allée, clôture), marge 4 m ;
        //  - leur agence avec son parking (Agence des Fox, à côté de la villa), marge 6 m ;
        //  - leur villa (Domaine des Fox), marge 15 m ;
        //  - FOX REALTY sur Main Street : enclave dans le centre-ville des Hill (la plus petite zone l'emporte), marge 1,5 m.
        static readonly Color CouleurFox = new Color(1f, 0.5f, 0.15f);

        static void TracerFox(Transform racine)
        {
            ZoneSurBatiments(racine, "Territoire des Fox — résidences", Clan.Fox, CouleurFox, new List<string> { ResidentielCarte.nom }, 4f, RectPlan(ResidentielCarte));
            ZoneSurBatiments(racine, "Territoire des Fox — agence et parking", Clan.Fox, CouleurFox, new List<string> { AgenceFoxCarte.nom }, 6f, RectPlan(AgenceFoxCarte));
            ZoneSurBatiments(racine, "Territoire des Fox — villa", Clan.Fox, CouleurFox, new List<string> { DomaineFoxCarte.nom }, 15f, RectPlan(DomaineFoxCarte));
            ZoneSurBatiments(racine, "Territoire des Fox — FOX REALTY", Clan.Fox, CouleurFox, new List<string> { "FOX REALTY" }, 1.5f, Rect.zero);
        }

        // Remplace toutes les zones d'un clan par un nouveau tracé (Ctrl+Z les rend).
        static void Retracer(Clan clan, System.Action<Transform> tracer)
        {
            var racineObjet = GameObject.Find(RacineTerritoires);
            if (!racineObjet)
            {
                racineObjet = new GameObject(RacineTerritoires);
                Undo.RegisterCreatedObjectUndo(racineObjet, "Territoires des clans");
            }
            int retires = 0;
            foreach (var t in Object.FindObjectsByType<TerritoireClan>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.clan != clan) continue;
                Undo.DestroyObjectImmediate(t.gameObject);
                retires++;
            }
            tracer(racineObjet.transform);
            EditorSceneManager.MarkSceneDirty(racineObjet.scene);
            Selection.activeGameObject = racineObjet;
            Debug.Log($"Ranch : territoires des {clan} retracés ({retires} ancienne(s) zone(s) remplacée(s), Ctrl+Z pour revenir). Enregistre la scène.");
        }

        // Les Reed (2026-11-12, Benjamin : « dans le désert ; plus anciens que les Hill, ils ont perdu leur pouvoir en deux générations et
        // veulent reprendre leur place ; ils ont gardé des contacts avec des commerces et des habitants ; la décharge des véhicules est à eux ;
        // un ou deux commerces en ville ») :
        //  - le désert (ReliefDesert : zone de x -620 à 45, z -760 à -120 ; le hameau du désert compris) ;
        //    leur ranch et la casse auto y sont déplacés (DeplacementRanchReed) : pas de zone à part ;
        //  - UNE boutique à Beckwood, en ENCLAVE dans le centre-ville des Hill (la plus petite zone l'emporte) : REED FEED & SUPPLY.
        static readonly Color CouleurReed = new Color(0.6f, 0.85f, 0.5f);

        static void TracerReed(Transform racine)
        {
            // tout le désert (leur ranch et la casse y sont déplacés : DeplacementRanchReed) ; pas de zone à part pour eux
            TracerDesertReed(racine);
            // une seule boutique en ville (2026-11-12, Benjamin : « les Reed n'ont qu'une boutique, pas deux » : ANTIQUES retirée)
            ZoneSurBatiments(racine, NomZoneBoutiqueReed, Clan.Reed, CouleurReed, new List<string> { "REED FEED & SUPPLY" }, 1.5f, Rect.zero);
        }

        // Les zones des Hill, chacune sur l'emprise de ses bâtiments dans la scène ouverte (+ marge), sinon sur le plan.
        static void TracerHill(Transform racine)
        {
            // centre-ville : tous les commerces de Beckwood (la mairie et le shérif en font partie), rues et trottoirs compris
            var enseignes = new List<string>();
            foreach (var rangee in CommercesBeckwood)
                foreach (var troncon in rangee)
                    foreach (var c in troncon) enseignes.Add(c.enseigne);
            // (le shérif a sa propre zone : il a été déplacé hors du centre-ville, DeplacementSherif ; les commerces des autres clans
            // restent dans le rectangle, leurs enclaves l'emportent)
            enseignes.Remove("SHERIFF");
            ZoneSurBatiments(racine, "Territoire des Hill — centre-ville", enseignes, 8f,
                new Rect(XOuestVille, ZSudVille, XEstVille - XOuestVille, ZNordVille - ZSudVille));
            ZoneSurBatiments(racine, "Territoire des Hill — shérif", Clan.Hill, CouleurHill, new List<string> { "SHERIFF" }, 6f, Rect.zero);
            // route commerciale
            ZoneSurBatiments(racine, "Territoire des Hill — route commerciale", new List<string> { "Motel", "Supermarche", "FastFood", "Concessionnaire" }, 10f,
                RectPlan(RouteCommercialeCarte));
            // l'arène de rodéo de la ville (pas celle du ranch des Hill : elle est dans leur domaine)
            ZoneSurBatiments(racine, "Territoire des Hill — rodéo", new List<string> { "AreneRodeo" }, 10f, RectPlan(new LieuCarte("Rodéo", 662, 465, 76, 50)));
            // leur domaine
            ZoneSurBatiments(racine, "Territoire des Hill — domaine", new List<string> { DomaineHillCarte.nom }, 15f, RectPlan(DomaineHillCarte));
        }

        // ───── Le désert des Reed, suivi sur le sol ─────

        const string NomZoneDesertReed = "Territoire des Reed — désert", NomZoneBoutiqueReed = "Territoire des Reed — REED FEED & SUPPLY";

        // 2026-11-12, Benjamin : « retrace mieux juste le désert, pas tout » : seule la zone du désert est refaite (les autres zones des Reed
        // ne bougent pas).
        [OutilRanch("Ranch/Migrations/Retracer le désert des Reed (carte ouverte)")]
        public static void RetracerDesertReed()
        {
            var racineObjet = GameObject.Find(RacineTerritoires);
            if (!racineObjet)
            {
                racineObjet = new GameObject(RacineTerritoires);
                Undo.RegisterCreatedObjectUndo(racineObjet, "Territoires des clans");
            }
            foreach (var t in Object.FindObjectsByType<TerritoireClan>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.clan == Clan.Reed && t.name == NomZoneDesertReed) Undo.DestroyObjectImmediate(t.gameObject);
            TracerDesertReed(racineObjet.transform);
            EditorSceneManager.MarkSceneDirty(racineObjet.scene);
            Debug.Log("Ranch : désert des Reed retracé (Ctrl+Z pour revenir). Enregistre la scène.");
        }

        // Le contour du désert d'après le SOL PEINT : une grille de 5 m sur la région du désert (x -650 à 45, z -790 à -90 ; bord est à x 45 :
        // la zone industrielle et la ville restent dehors) ; une case est du désert si le sable + la roche rouge y font au moins la moitié du
        // sol. On garde le plus grand morceau d'un seul tenant, on bouche ses trous (pistes en terre, hameau), on lisse, on suit son bord,
        // puis on le simplifie (écart de 6 m au plus). Sans terrain ou sans ces couches : l'ancien rectangle, avec un avertissement.
        static void TracerDesertReed(Transform racine)
        {
            const float pas = 5f, x0 = -650f, x1 = 45f, z0 = -790f, z1 = -90f;
            int nx = Mathf.CeilToInt((x1 - x0) / pas), nz = Mathf.CeilToInt((z1 - z0) / pas);
            var desert = new bool[nx, nz];
            int cases = 0;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    if (EstDuDesert(new Vector3(x0 + (i + 0.5f) * pas, 0f, z0 + (j + 0.5f) * pas))) { desert[i, j] = true; cases++; }

            List<Vector2> contour = null;
            if (cases > 20)
            {
                desert = PlusGrandMorceau(desert);
                BoucherTrous(desert);
                desert = Lisser(desert);
                contour = Simplifier(Bord(desert, x0, z0, pas), 6f);
            }
            if (contour == null || contour.Count < 3)
            {
                Debug.LogWarning("Ranch : désert des Reed : pas de sable ni de roche rouge trouvés sur le terrain de la scène ouverte, zone posée en rectangle d'après le plan.");
                float ouest = CentreZoneDesert.x - DemiZoneDesert.x, sud = CentreZoneDesert.y - DemiZoneDesert.y, nord = CentreZoneDesert.y + DemiZoneDesert.y;
                Territoire(racine, NomZoneDesertReed, Clan.Reed, CouleurReed, (ouest, sud), (45f, sud), (45f, nord), (ouest, nord));
                return;
            }
            var coins = new (float, float)[contour.Count];
            for (int k = 0; k < contour.Count; k++) coins[k] = (contour[k].x, contour[k].y);
            Territoire(racine, NomZoneDesertReed, Clan.Reed, CouleurReed, coins);
            Debug.Log($"Ranch : désert des Reed : {contour.Count} coins, suivi sur le sable et la roche rouge du terrain.");
        }

        // Sable + roche rouge ≥ 50 % du sol à ce point (terrains de la scène).
        static bool EstDuDesert(Vector3 p)
        {
            foreach (var terrain in Terrain.activeTerrains)
            {
                var d = terrain ? terrain.terrainData : null;
                if (!d) continue;
                Vector3 o = terrain.GetPosition();
                float u = (p.x - o.x) / d.size.x, v = (p.z - o.z) / d.size.z;
                if (u < 0f || u > 1f || v < 0f || v > 1f) continue;
                var couches = d.terrainLayers;
                int ax = Mathf.Clamp(Mathf.FloorToInt(u * d.alphamapWidth), 0, d.alphamapWidth - 1);
                int ay = Mathf.Clamp(Mathf.FloorToInt(v * d.alphamapHeight), 0, d.alphamapHeight - 1);
                var poids = d.GetAlphamaps(ax, ay, 1, 1);
                float somme = 0f;
                for (int l = 0; l < couches.Length && l < poids.GetLength(2); l++)
                    if (couches[l] && (couches[l].name.Contains("Sable") || couches[l].name.Contains("RocheRouge"))) somme += poids[0, 0, l];
                return somme >= 0.5f;
            }
            return false;
        }

        // Le plus grand morceau d'un seul tenant (cases voisines par un côté).
        static bool[,] PlusGrandMorceau(bool[,] g)
        {
            int nx = g.GetLength(0), nz = g.GetLength(1);
            var numero = new int[nx, nz];
            int meilleur = 0, tailleMeilleur = 0, courant = 0;
            var pile = new Stack<Vector2Int>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    if (!g[i, j] || numero[i, j] != 0) continue;
                    courant++;
                    int taille = 0;
                    pile.Push(new Vector2Int(i, j));
                    numero[i, j] = courant;
                    while (pile.Count > 0)
                    {
                        var c = pile.Pop();
                        taille++;
                        foreach (var v in Voisins(c, nx, nz))
                            if (g[v.x, v.y] && numero[v.x, v.y] == 0) { numero[v.x, v.y] = courant; pile.Push(v); }
                    }
                    if (taille > tailleMeilleur) { tailleMeilleur = taille; meilleur = courant; }
                }
            var resultat = new bool[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++) resultat[i, j] = numero[i, j] == meilleur;
            return resultat;
        }

        // Ce qui n'est pas relié au bord de la grille par du « non-désert » est un trou : il devient du désert.
        static void BoucherTrous(bool[,] g)
        {
            int nx = g.GetLength(0), nz = g.GetLength(1);
            var dehors = new bool[nx, nz];
            var pile = new Stack<Vector2Int>();
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    if ((i == 0 || j == 0 || i == nx - 1 || j == nz - 1) && !g[i, j]) { dehors[i, j] = true; pile.Push(new Vector2Int(i, j)); }
            while (pile.Count > 0)
            {
                var c = pile.Pop();
                foreach (var v in Voisins(c, nx, nz))
                    if (!g[v.x, v.y] && !dehors[v.x, v.y]) { dehors[v.x, v.y] = true; pile.Push(v); }
            }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                    if (!dehors[i, j]) g[i, j] = true;
        }

        // Une passe de majorité (3 × 3) : les dents d'une case disparaissent ; puis à nouveau le plus grand morceau.
        static bool[,] Lisser(bool[,] g)
        {
            int nx = g.GetLength(0), nz = g.GetLength(1);
            var r = new bool[nx, nz];
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    int n = 0;
                    for (int a = -1; a <= 1; a++)
                        for (int b = -1; b <= 1; b++)
                        {
                            int x = i + a, z = j + b;
                            if (x >= 0 && z >= 0 && x < nx && z < nz && g[x, z]) n++;
                        }
                    r[i, j] = n >= 5;
                }
            r = PlusGrandMorceau(r);
            BoucherTrous(r);
            return r;
        }

        static IEnumerable<Vector2Int> Voisins(Vector2Int c, int nx, int nz)
        {
            if (c.x > 0) yield return new Vector2Int(c.x - 1, c.y);
            if (c.x < nx - 1) yield return new Vector2Int(c.x + 1, c.y);
            if (c.y > 0) yield return new Vector2Int(c.x, c.y - 1);
            if (c.y < nz - 1) yield return new Vector2Int(c.x, c.y + 1);
        }

        // Le bord du morceau : les côtés de cases entre désert et non-désert, enchaînés (le désert à gauche), en mètres. La plus longue boucle.
        static List<Vector2> Bord(bool[,] g, float x0, float z0, float pas)
        {
            int nx = g.GetLength(0), nz = g.GetLength(1);
            bool D(int i, int j) => i >= 0 && j >= 0 && i < nx && j < nz && g[i, j];
            var suivants = new Dictionary<Vector2Int, List<Vector2Int>>();
            void Cote(Vector2Int a, Vector2Int b)
            {
                if (!suivants.TryGetValue(a, out var l)) suivants[a] = l = new List<Vector2Int>();
                l.Add(b);
            }
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < nz; j++)
                {
                    if (!g[i, j]) continue;
                    // coins de la case (i, j) : (i, j) bas-gauche … ; sens inverse des aiguilles d'une montre, désert à gauche
                    if (!D(i, j - 1)) Cote(new Vector2Int(i, j), new Vector2Int(i + 1, j));
                    if (!D(i + 1, j)) Cote(new Vector2Int(i + 1, j), new Vector2Int(i + 1, j + 1));
                    if (!D(i, j + 1)) Cote(new Vector2Int(i + 1, j + 1), new Vector2Int(i, j + 1));
                    if (!D(i - 1, j)) Cote(new Vector2Int(i, j + 1), new Vector2Int(i, j));
                }
            List<Vector2Int> meilleure = null;
            while (suivants.Count > 0)
            {
                var depart = default(Vector2Int);
                foreach (var k in suivants.Keys) { depart = k; break; }
                var boucle = new List<Vector2Int>();
                var p = depart;
                while (suivants.TryGetValue(p, out var l) && l.Count > 0)
                {
                    boucle.Add(p);
                    var n = l[l.Count - 1];
                    l.RemoveAt(l.Count - 1);
                    if (l.Count == 0) suivants.Remove(p);
                    p = n;
                    if (p == depart) break;
                }
                if (meilleure == null || boucle.Count > meilleure.Count) meilleure = boucle;
            }
            var resultat = new List<Vector2>();
            if (meilleure != null)
                foreach (var c in meilleure) resultat.Add(new Vector2(x0 + c.x * pas, z0 + c.y * pas));
            return resultat;
        }

        // Douglas-Peucker sur une boucle fermée : on garde les coins qui s'écartent de plus de « ecart » m.
        static List<Vector2> Simplifier(List<Vector2> boucle, float ecart)
        {
            if (boucle.Count < 4) return boucle;
            // coupée en deux au point le plus éloigné du premier
            int loin = 0;
            for (int k = 1; k < boucle.Count; k++)
                if ((boucle[k] - boucle[0]).sqrMagnitude > (boucle[loin] - boucle[0]).sqrMagnitude) loin = k;
            var garder = new bool[boucle.Count];
            garder[0] = garder[loin] = true;
            void DP(int a, int b)   // de a à b (b peut être boucle.Count : le premier point)
            {
                Vector2 pa = boucle[a % boucle.Count], pb = boucle[b % boucle.Count];
                float max = 0f;
                int choisi = -1;
                for (int k = a + 1; k < b; k++)
                {
                    float d = DistanceSegment(boucle[k], pa, pb);
                    if (d > max) { max = d; choisi = k; }
                }
                if (choisi < 0 || max <= ecart) return;
                garder[choisi] = true;
                DP(a, choisi);
                DP(choisi, b);
            }
            DP(0, loin);
            DP(loin, boucle.Count);
            var r = new List<Vector2>();
            for (int k = 0; k < boucle.Count; k++) if (garder[k]) r.Add(boucle[k]);
            return r;
        }

        // (DistanceSegment : celle de ReliefSud)

        // Une zone rectangulaire autour des objets de ces noms dans la scène ouverte (+ marge) ; aucun trouvé : le rectangle du plan.
        static void ZoneSurBatiments(Transform racine, string nom, List<string> noms, float marge, Rect surLePlan) =>
            ZoneSurBatiments(racine, nom, Clan.Hill, CouleurHill, noms, marge, surLePlan);

        // (surLePlan vide : pas de zone si les bâtiments manquent)
        static void ZoneSurBatiments(Transform racine, string nom, Clan clan, Color couleur, List<string> noms, float marge, Rect surLePlan)
        {
            bool trouve = false;
            var boite = new Bounds();
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!noms.Contains(t.name) || t.GetComponentInParent<TerritoireClan>()) continue;
                foreach (var r in t.GetComponentsInChildren<Renderer>(true))
                {
                    if (!trouve) { boite = r.bounds; trouve = true; }
                    else boite.Encapsulate(r.bounds);
                }
            }
            Rect zone = trouve
                ? Rect.MinMaxRect(boite.min.x - marge, boite.min.z - marge, boite.max.x + marge, boite.max.z + marge)
                : surLePlan;
            if (!trouve && surLePlan.width <= 0f)
            {
                Debug.LogWarning($"Ranch : {nom} : introuvable dans la scène ouverte, pas de zone.");
                return;
            }
            if (!trouve) Debug.LogWarning($"Ranch : {nom} : bâtiments introuvables dans la scène ouverte, tracé posé d'après le plan du générateur.");
            Territoire(racine, nom, clan, couleur,
                (zone.xMin, zone.yMin), (zone.xMax, zone.yMin), (zone.xMax, zone.yMax), (zone.xMin, zone.yMax));
        }

        // Le rectangle d'un lieu du plan, en coordonnées de la scène (x, z).
        static Rect RectPlan(LieuCarte lieu)
        {
            Vector3 c = lieu.Centre;
            Vector2 taille = lieu.Taille;
            return new Rect(c.x - taille.x / 2f, c.z - taille.y / 2f, taille.x, taille.y);
        }

        static void Territoire(Transform parent, string nom, Clan clan, Color couleur, params (float x, float z)[] coins)
        {
            var objet = new GameObject(nom);
            Undo.RegisterCreatedObjectUndo(objet, nom);
            objet.transform.SetParent(parent, false);
            var t = objet.AddComponent<TerritoireClan>();
            t.clan = clan;
            t.couleur = couleur;
            t.points = new List<Vector3>();
            foreach (var (x, z) in coins) t.points.Add(new Vector3(x, 0f, z));
        }
    }
}

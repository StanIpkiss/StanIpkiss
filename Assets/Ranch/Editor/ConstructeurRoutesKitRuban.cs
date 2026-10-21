using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Ranch.Editeur
{
    // La géométrie des routes du pack (ConstructeurRoutesKit). Une route = UN seul ruban de mesh, pas des tuiles posées bout à
    // bout : le profil du Road_Straight (chaussée, lignes, trottoirs et leurs joints de dalles, bordure, talus de terre) est
    // découpé puis déformé le long du tracé, module de 8 m après module de 8 m. Les modules se raccordent sommet pour sommet :
    // plus de fentes, de recouvrement ni de double ligne dans les virages. Les matériaux, les UV et les joints de dalles sont
    // ceux du modèle du pack (la texture de la chaussée est répétée tous les 8 m, comme sur une tuile).
    //
    // La largeur ne se règle pas en étirant le modèle (les lignes, les bordures et les rayons des coins grossiraient avec) :
    // AplatirKit déplace chaque point de la coupe selon des zones. Au centre (0,3 m) et au bord (0,5 m) de la chaussée, là
    // où sont les lignes, rien ne change ; entre les deux, la chaussée est étirée ; la bordure ne change pas ; les dalles du
    // trottoir sont étirées (ou pas) ; tout ce qui est plus loin est simplement décalé. Les jonctions (Road_T, Road_Cross)
    // sont déformées de la même façon dans les deux directions : leurs angles arrondis et leurs trottoirs restent ceux du
    // modèle, seule la chaussée s'élargit.
    public static partial class ConstructeurScene
    {
        struct SommetKit
        {
            public Vector3 p, n;
            public Vector2 uv;
        }

        class TriKit
        {
            public SommetKit a, b, c;
            public int sous, cap;       // sous-maillage ; -1 / +1 : face collée au bout du modèle (x = -4 / x = 4), 0 sinon
        }

        // Un triangle du profil d'un modèle : ses sommets, son sous-maillage, et dans quelle zone de la coupe il est, selon x
        // et selon z (0 : autour de l'axe, 1 : dans la chaussée, 2 : plus loin ; le signe du côté pour la zone 1).
        struct TriBaseKit
        {
            public int a, b, c, sous, cap, zoneX, zoneZ, signeX, signeZ;
        }

        // Le profil d'un modèle, découpé et « soudé » (sommets uniques).
        class BaseKit
        {
            public readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<TriBaseKit> tris = new List<TriBaseKit>();
            public int sousMaillages;
        }

        // La géométrie d'un mesh, prête à devenir un Mesh.
        class DonneesRubanKit
        {
            public readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public List<int>[] tris;
            public readonly List<string> supplements = new List<string>();   // les sous-maillages en plus du modèle : une sorte de flèche chacun
        }

        // Le tracé d'une route avec ses hauteurs et sa largeur à chaque abscisse.
        class ProfilKit
        {
            public CheminKit chemin;
            public float[] hauteurs;
            public System.Func<float, float> ha, q;     // demi-largeur de chaussée et largeur des dalles du trottoir
            public string surface = "Jaune";            // "Jaune" (double ligne jaune) ou "Blanc" (tirets blancs : les petites routes)
            public string flecheDebut, flecheFin;       // flèches de virage au début et à la fin ("L", "R", "LR") ou null
        }

        const float DemiLongueurModeleKit = 4f;

        // Les plans de coupe : (axe 0 = x, 1 = z ; valeur). Pour un ruban : tous les 2 m le long de la route (x) et les
        // limites des zones de la coupe (z) ; pour une jonction : les limites des zones, dans les deux directions.
        static readonly (int axe, float valeur)[] PlansRubanKit = PlansKit(true);
        static readonly (int axe, float valeur)[] PlansJonctionKit = PlansKit(false);

        static (int, float)[] PlansKit(bool ruban)
        {
            var plans = new List<(int, float)>();
            foreach (float z in new[] { 0.3f, 2f, 2.5f, 2.77f, 3.97f })
                foreach (float signe in new[] { -1f, 1f })
                {
                    plans.Add((1, signe * z));
                    if (!ruban) plans.Add((0, signe * z));
                }
            if (ruban) foreach (float x in new[] { -2f, 0f, 2f }) plans.Add((0, x));
            return plans.ToArray();
        }

        // ───── La largeur ─────

        const float CentreZoneKit = 0.3f, BordChausseeKit = 2f, LargeurVoieModeleKit = 1.7f, LargeurBordsKit = 0.8f;

        // Dans quelle zone de la coupe est la coordonnée « c » d'un triangle (la moyenne de ses sommets) : 0 autour de l'axe
        // (jusqu'à 0,3 m, où sont les lignes centrales et les barres du passage piéton du milieu), 1 dans la chaussée (de 0,3 à
        // 2 m), 2 plus loin (ligne de bord, bordure, dalles…).
        static int ZoneKit(float c)
        {
            float a = Mathf.Abs(c);
            return a < CentreZoneKit ? 0 : a < BordChausseeKit ? 1 : 2;
        }

        // Combien de fois on recopie la zone de chaussée du modèle (1,7 m) pour une demi-largeur « ha » : elle est répétée plutôt
        // qu'étirée, ainsi les barres d'un passage piéton (une tous les 0,57 m, trois par zone) et le grain de l'asphalte
        // gardent leur taille ; chaque copie n'est étirée que de quelques pour cent.
        static int CopiesChausseeKit(float ha)
        {
            float brut = (ha - LargeurBordsKit) / LargeurVoieModeleKit;
            // Une route large a un nombre PAIR de copies : le tiret qui sépare ses deux voies (par sens) tombe pile au milieu entre
            // la ligne centrale et la ligne de bord, et les deux voies ont la même largeur.
            return ha < 3.4f ? Mathf.Max(1, Mathf.RoundToInt(brut)) : 2 * Mathf.Max(1, Mathf.RoundToInt(brut / 2f));
        }

        // Où va le point « c » de la coupe du modèle (c : distance à l'axe, en m) quand la demi-largeur de la chaussée est
        // « ha » et les dalles du trottoir « q » fois plus larges que celles du modèle. « zone », « copie » et « copies » :
        // la zone du triangle (ZoneKit) et laquelle des copies de la chaussée il fait. Les zones du modèle : 0 à 0,3 (autour de
        // la ligne centrale, inchangée), 0,3 à 2 (la chaussée, copiée), 2 à 2,5 (la ligne de bord, décalée), 2,5 à 2,77 (la
        // bordure, décalée), 2,77 à 3,97 (les dalles, étirées de « q »), puis le biseau (0,03 m) et ce qui est plus loin,
        // décalés.
        static float AplatirKit(float c, float ha, float q, int zone, int copie, int copies)
        {
            float a = Mathf.Abs(c), r;
            if (zone == 1)
            {
                float voie = (ha - LargeurBordsKit) / copies;
                r = CentreZoneKit + copie * voie + (a - CentreZoneKit) * (voie / LargeurVoieModeleKit);
            }
            // Les sommets d'un triangle des zones 0 et 2 qui sont sur la frontière de la zone de chaussée (0,3 m ou 2 m, à
            // un millionième près : les plans de coupe ne tombent jamais pile) vont du bon côté, quelle que soit l'erreur
            // d'arrondi : à moins de 1,15 m c'est le centre, au-delà c'est la ligne de bord.
            else if (a < (CentreZoneKit + BordChausseeKit) / 2f) r = Mathf.Min(a, CentreZoneKit);
            else if (a <= 2.5f) r = ha - 0.5f + Mathf.Max(0f, a - BordChausseeKit);
            else if (a <= 2.77f) r = ha + (a - 2.5f);
            else if (a <= 3.97f) r = ha + 0.27f + (a - 2.77f) * q;
            else r = ha + 0.27f + 1.2f * q + (a - 3.97f);
            return c < 0f ? -r : r;
        }

        // ───── Le profil du modèle ─────

        // « donnees » : par triangle, 25 nombres : le sous-maillage puis, pour chacun des 3 sommets, position (3), normale
        // (3) et uv (2). Calcul pur (pas d'appel au moteur), pour pouvoir être essayé hors d'Unity.
        static BaseKit ConstruireBaseKit(float[] donnees, int sousMaillages, (int axe, float valeur)[] plans)
        {
            var tris = new List<TriKit>();
            for (int t = 0; t + 24 < donnees.Length; t += 25)
            {
                var tri = new TriKit { sous = (int)donnees[t] };
                var sommets = new SommetKit[3];
                for (int k = 0; k < 3; k++)
                {
                    int o = t + 1 + k * 8;
                    sommets[k] = new SommetKit
                    {
                        p = new Vector3(donnees[o], donnees[o + 1], donnees[o + 2]),
                        n = new Vector3(donnees[o + 3], donnees[o + 4], donnees[o + 5]),
                        uv = new Vector2(donnees[o + 6], donnees[o + 7]),
                    };
                }
                tri.a = sommets[0]; tri.b = sommets[1]; tri.c = sommets[2];
                float xMin = Mathf.Min(tri.a.p.x, tri.b.p.x, tri.c.p.x), xMax = Mathf.Max(tri.a.p.x, tri.b.p.x, tri.c.p.x);
                tri.cap = xMax < -DemiLongueurModeleKit + 0.1f ? -1 : xMin > DemiLongueurModeleKit - 0.1f ? 1 : 0;
                tris.Add(tri);
            }
            foreach (var (axe, valeur) in plans) tris = TrancherKit(tris, axe, valeur);

            var base_ = new BaseKit { sousMaillages = sousMaillages };
            var index = new Dictionary<(int, int, int, int, int, int, int, int), int>();
            int Sommet(SommetKit s)
            {
                var cle = (Mathf.RoundToInt(s.p.x * 2000f), Mathf.RoundToInt(s.p.y * 2000f), Mathf.RoundToInt(s.p.z * 2000f),
                           Mathf.RoundToInt(s.n.x * 200f), Mathf.RoundToInt(s.n.y * 200f), Mathf.RoundToInt(s.n.z * 200f),
                           Mathf.RoundToInt(s.uv.x * 2000f), Mathf.RoundToInt(s.uv.y * 2000f));
                if (index.TryGetValue(cle, out int i)) return i;
                base_.p.Add(s.p);
                base_.n.Add(s.n);
                base_.uv.Add(s.uv);
                return index[cle] = base_.p.Count - 1;
            }
            foreach (var t in tris)
            {
                float cx = (t.a.p.x + t.b.p.x + t.c.p.x) / 3f, cz = (t.a.p.z + t.b.p.z + t.c.p.z) / 3f;
                base_.tris.Add(new TriBaseKit
                {
                    a = Sommet(t.a), b = Sommet(t.b), c = Sommet(t.c), sous = t.sous, cap = t.cap,
                    zoneX = ZoneKit(cx), zoneZ = ZoneKit(cz), signeX = cx < 0f ? -1 : 1, signeZ = cz < 0f ? -1 : 1,
                });
            }
            return base_;
        }

        // Combien de triangles d'une base sont à cheval sur deux zones de la coupe (0 attendu) : ils seraient déformés de
        // travers (des éclats de lignes jaunes sur la chaussée). Sert au journal de PoserRoutesKit.
        static int TrianglesACheval(BaseKit modele, bool selonX)
        {
            int nombre = 0;
            foreach (var t in modele.tris)
            {
                float a = Mathf.Abs(selonX ? modele.p[t.a].x : modele.p[t.a].z), b = Mathf.Abs(selonX ? modele.p[t.b].x : modele.p[t.b].z), c = Mathf.Abs(selonX ? modele.p[t.c].x : modele.p[t.c].z);
                int zone = selonX ? t.zoneX : t.zoneZ;
                if (zone == 1 && (Mathf.Min(a, b, c) < CentreZoneKit - 1e-3f || Mathf.Max(a, b, c) > BordChausseeKit + 1e-3f)) nombre++;
                else if (zone == 0 && Mathf.Max(a, b, c) > CentreZoneKit + 1e-3f) nombre++;
                else if (zone == 2 && Mathf.Min(a, b, c) < BordChausseeKit - 1e-3f) nombre++;
            }
            return nombre;
        }

        static SommetKit MilieuKit(SommetKit a, SommetKit b, int axe, float valeur)
        {
            float va = axe == 0 ? a.p.x : a.p.z, vb = axe == 0 ? b.p.x : b.p.z;
            float t = (valeur - va) / (vb - va);
            var n = Vector3.Lerp(a.n, b.n, t);
            var p = Vector3.Lerp(a.p, b.p, t);
            // Le sommet est exactement sur le plan de coupe (l'interpolation peut le laisser à un millionième près, et
            // ZoneKit / AplatirKit comparent à ces valeurs).
            if (axe == 0) p.x = valeur; else p.z = valeur;
            return new SommetKit { p = p, n = n.sqrMagnitude > 1e-8f ? n.normalized : a.n, uv = Vector2.Lerp(a.uv, b.uv, t) };
        }

        // Coupe les triangles par le plan « x = valeur » (axe 0) ou « z = valeur » (axe 1) ; l'ordre des sommets, donc le
        // sens des faces, est conservé.
        static List<TriKit> TrancherKit(List<TriKit> tris, int axe, float valeur)
        {
            const float eps = 1e-4f;
            var sortie = new List<TriKit>();
            TriKit Nouveau(TriKit modele, SommetKit a, SommetKit b, SommetKit c) => new TriKit { a = a, b = b, c = c, sous = modele.sous, cap = modele.cap };
            foreach (var t in tris)
            {
                var s = new[] { t.a, t.b, t.c };
                var signe = new int[3];
                for (int i = 0; i < 3; i++)
                {
                    float d = (axe == 0 ? s[i].p.x : s[i].p.z) - valeur;
                    signe[i] = d < -eps ? -1 : d > eps ? 1 : 0;
                }
                bool moins = signe[0] < 0 || signe[1] < 0 || signe[2] < 0, plus = signe[0] > 0 || signe[1] > 0 || signe[2] > 0;
                if (!(moins && plus)) { sortie.Add(t); continue; }
                int zero = System.Array.IndexOf(signe, 0);
                if (zero >= 0)
                {
                    // Un sommet sur le plan, les deux autres de part et d'autre : on coupe l'arête opposée.
                    var a = s[zero]; var b = s[(zero + 1) % 3]; var c = s[(zero + 2) % 3];
                    var m = MilieuKit(b, c, axe, valeur);
                    sortie.Add(Nouveau(t, a, b, m));
                    sortie.Add(Nouveau(t, a, m, c));
                    continue;
                }
                // Un sommet seul d'un côté, les deux autres de l'autre.
                int seul = signe[0] == signe[1] ? 2 : signe[0] == signe[2] ? 1 : 0;
                var p = s[seul]; var q = s[(seul + 1) % 3]; var r = s[(seul + 2) % 3];
                var pq = MilieuKit(p, q, axe, valeur);
                var pr = MilieuKit(p, r, axe, valeur);
                sortie.Add(Nouveau(t, p, pq, pr));
                sortie.Add(Nouveau(t, pq, q, r));
                sortie.Add(Nouveau(t, pq, r, pr));
            }
            return sortie;
        }

        // Lit le modèle d'une tuile dans son prefab (positions dans le repère de sa racine), au format de ConstruireBaseKit.
        // Le mesh doit être lisible : sinon l'importateur du FBX est passé en « Read/Write ».
        static float[] DonneesDuModeleKit(GameObject prefab, out int sousMaillages)
        {
            var filtre = prefab.GetComponentInChildren<MeshFilter>();
            var mesh = filtre.sharedMesh;
            if (mesh.vertexCount > 0 && mesh.vertices.Length == 0)
            {
                string chemin = AssetDatabase.GetAssetPath(mesh);
                if (AssetImporter.GetAtPath(chemin) is ModelImporter importateur)
                {
                    importateur.isReadable = true;
                    importateur.SaveAndReimport();
                    mesh = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
                    if (!mesh) mesh = prefab.GetComponentInChildren<MeshFilter>().sharedMesh;
                }
            }
            var matrice = prefab.transform.worldToLocalMatrix * filtre.transform.localToWorldMatrix;
            var positions = mesh.vertices;
            var normales = mesh.normals;
            var uvs = mesh.uv;
            sousMaillages = mesh.subMeshCount;
            var donnees = new List<float>();
            for (int sous = 0; sous < mesh.subMeshCount; sous++)
            {
                var indices = mesh.GetTriangles(sous);
                for (int t = 0; t + 2 < indices.Length; t += 3)
                {
                    donnees.Add(sous);
                    for (int k = 0; k < 3; k++)
                    {
                        int i = indices[t + k];
                        var p = matrice.MultiplyPoint3x4(positions[i]);
                        var n = normales.Length > i ? matrice.MultiplyVector(normales[i]).normalized : Vector3.up;
                        var uv = uvs.Length > i ? uvs[i] : Vector2.zero;
                        donnees.AddRange(new[] { p.x, p.y, p.z, n.x, n.y, n.z, uv.x, uv.y });
                    }
                }
            }
            return donnees.ToArray();
        }

        // ───── Le ruban d'une route ─────

        // Le tracé d'une route (arrondi, raccordé à ses jonctions), la hauteur de sa chaussée et sa largeur à chaque abscisse.
        // Rend null si elle est trop courte.
        static ProfilKit ProfilDeVoieKit(VoieKit voie, System.Func<Vector2, float> sol)
        {
            var arrondi = CheminArrondiKit(voie.points).Reechantillonne(1f);
            float debut = voie.brasDebut.retrait, fin = arrondi.Total - voie.brasFin.retrait;
            if (fin - debut < 1.2f) return null;

            // Là où la route rejoint une jonction, ses 8 premiers mètres prolongent exactement le bras de la tuile (même axe,
            // même position) ; elle rejoint ensuite son tracé arrondi par UNE courbe (cubique d'Hermite) qui part dans la
            // direction du bras et arrive dans celle du tracé : pas de coude ni de fente au raccord, et pas d'ondulation (un
            // décalage ajouté au tracé, lui, en fait).
            float fondu = Mathf.Min(50f, (fin - debut) * 0.5f), pied = Mathf.Min(LongueurTuileKit, fondu / 3f);
            var points = new List<Vector2>();
            // Les points de la courbe d'Hermite de a (tangente ta) à b (tangente tb), sans le premier.
            void Hermite(List<Vector2> sortie, Vector2 a, Vector2 ta, Vector2 b, Vector2 tb)
            {
                float corde = Vector2.Distance(a, b);
                int pas = Mathf.Max(4, Mathf.CeilToInt(corde));
                for (int i = 1; i <= pas; i++)
                {
                    float t = i / (float)pas, t2 = t * t, t3 = t2 * t;
                    sortie.Add((2f * t3 - 3f * t2 + 1f) * a + (t3 - 2f * t2 + t) * corde * ta + (-2f * t3 + 3f * t2) * b + (t3 - t2) * corde * tb);
                }
            }
            float debutMilieu = debut, finMilieu = fin;
            if (voie.brasDebut.axe.HasValue)
            {
                Vector2 ancre = voie.debut.position + voie.brasDebut.axe.Value * voie.brasDebut.retrait, axe = voie.brasDebut.axe.Value;
                for (float u = 0f; u < pied - 0.01f; u += 1f) points.Add(ancre + axe * u);
                points.Add(ancre + axe * pied);
                debutMilieu = debut + fondu;
                Hermite(points, ancre + axe * pied, axe, arrondi.Au(debutMilieu), arrondi.Tangente(debutMilieu));
            }
            else points.Add(arrondi.Au(debut));
            var apres = new List<Vector2>();
            if (voie.brasFin.axe.HasValue)
            {
                Vector2 ancre = voie.fin.position + voie.brasFin.axe.Value * voie.brasFin.retrait, axe = voie.brasFin.axe.Value;
                finMilieu = fin - fondu;
                Hermite(apres, arrondi.Au(finMilieu), arrondi.Tangente(finMilieu), ancre + axe * pied, -axe);
                for (float u = pied - 1f; u > 0.01f; u -= 1f) apres.Add(ancre + axe * u);
                apres.Add(ancre);
            }
            else apres.Add(arrondi.Au(fin));
            for (float s = debutMilieu + 1f; s < finMilieu - 0.5f; s += 1f) points.Add(arrondi.Au(s));
            points.AddRange(apres);
            var chemin = new CheminKit();
            foreach (var point in points) chemin.Ajouter(point);

            // La hauteur de la chaussée : celle du sol le long de l'axe, lissée sur une dizaine de mètres, et ramenée à celle
            // des nœuds aux deux bouts sur 40 m (la jonction est plate, à la hauteur du nœud : toutes les routes qui s'y
            // rejoignent sont donc au même niveau).
            var hauteurs = new float[chemin.Nombre];
            for (int i = 0; i < hauteurs.Length; i++) hauteurs[i] = sol(chemin.points[i]);
            for (int passe = 0; passe < 3; passe++)
            {
                var lisse = new float[hauteurs.Length];
                for (int i = 0; i < hauteurs.Length; i++)
                {
                    float somme = 0f;
                    for (int d = -4; d <= 4; d++) somme += hauteurs[Mathf.Clamp(i + d, 0, hauteurs.Length - 1)];
                    lisse[i] = somme / 9f;
                }
                hauteurs = lisse;
            }
            float ecartDebut = voie.debut.hauteur - hauteurs[0], ecartFin = voie.fin.hauteur - hauteurs[hauteurs.Length - 1];
            float fonduHauteur = Mathf.Min(40f, chemin.Total * 0.5f);
            for (int i = 0; i < hauteurs.Length; i++)
            {
                float s = chemin.Abscisse(i);
                hauteurs[i] += ecartDebut * (1f - Mathf.SmoothStep(0f, 1f, s / fonduHauteur))
                               + ecartFin * (1f - Mathf.SmoothStep(0f, 1f, (chemin.Total - s) / fonduHauteur));
            }

            // La largeur : la valeur des points de contrôle de la route, à l'abscisse proportionnelle sur ses points (la
            // longueur du tracé arrondi n'est pas tout à fait celle des points) : au premier point du ruban, la largeur de la
            // jonction, quelle que soit la distance à laquelle le ruban commence.
            var controlesHa = ControlesDeVoieKit(voie, true);
            var controlesQ = ControlesDeVoieKit(voie, false);
            float echelle = (voie.longueur > 0f ? voie.longueur : LongueurKit(voie.points)) / Mathf.Max(1f, chemin.Total);
            return new ProfilKit
            {
                chemin = chemin,
                hauteurs = hauteurs,
                surface = SurfaceDeVoieKit(voie, chemin.Au(chemin.Total * 0.5f)),
                flecheDebut = voie.brasDebut.fleche,
                flecheFin = voie.brasFin.fleche,
                ha = s => ValeurDeControlesKit(controlesHa, s * echelle),
                q = s => ValeurDeControlesKit(controlesQ, s * echelle),
            };
        }

        // Le marquage au centre d'une route : tirets blancs dans le centre-ville et autour, double ligne jaune sur la route qui
        // fait le tour de la carte (R18 et R19) et sur les routes loin de la ville.
        static string SurfaceDeVoieKit(VoieKit voie, Vector2 milieuScene)
        {
            if (voie.numero == 18 || voie.numero == 19) return "Jaune";
            float x = milieuScene.x + 400f, y = 400f - milieuScene.y;
            if (x < 330f || x > 700f || y < 150f || y > 640f) return "Jaune";
            // Les grandes rues de Beckwood : une ligne blanche continue entre les deux sens ; ailleurs, des tirets.
            return voie.ha >= 4.5f ? "Plein" : "Blanc";
        }

        // Déforme le profil du modèle le long du tracé : module de 8 m après module de 8 m (légèrement étirés pour tomber
        // juste), chaque sommet à l'abscisse de son x, décalé de AplatirKit(z) sur le côté, à la hauteur de la chaussée + y.
        // Calcul pur.
        static DonneesRubanKit ConstruireRubanKit(BaseKit modele, ProfilKit profil)
        {
            float longueur = profil.chemin.Total;
            if (longueur < 0.5f) return null;
            int modules = Mathf.Max(1, Mathf.RoundToInt(longueur / LongueurTuileKit));
            float pas = longueur / modules;
            // Les flèches : la route qui arrive à une jonction a sa flèche sur son dernier module de ce côté. Le modèle a la
            // flèche sur la voie de droite de celui qui roule vers le début du tracé ; à la fin, la texture est tournée d'un demi-tour.
            var supplements = new List<string>();
            int copiesRuban = CopiesChausseeKit(profil.ha(longueur * 0.5f));
            int SousMaillageDe(string variante)
            {
                int i = supplements.IndexOf(variante);
                if (i < 0) { supplements.Add(variante); i = supplements.Count - 1; }
                return modele.sousMaillages + i;
            }
            var donnees = new DonneesRubanKit { tris = new List<int>[modele.sousMaillages + 2 * 3] };
            for (int i = 0; i < donnees.tris.Length; i++) donnees.tris[i] = new List<int>();
            for (int m = 0; m < modules; m++)
            {
                // Le même nombre de copies sur toute la route (celui de sa largeur au milieu) : sinon les lignes de voies et les
                // flèches changent de voie d'un module à l'autre là où la route s'élargit.
                int copies = copiesRuban;
                var index = new Dictionary<(int, int, int, bool), int>();
                int Sommet(int i, int zone, int copie, bool tourne)
                {
                    var cle = (i, zone, copie, tourne);
                    if (index.TryGetValue(cle, out int deja)) return deja;
                    Vector3 bp = modele.p[i], bn = modele.n[i];
                    float s = (m + (bp.x + DemiLongueurModeleKit) / (2f * DemiLongueurModeleKit)) * pas;
                    Vector2 centre = profil.chemin.Au(s), tangente = profil.chemin.Tangente(s);
                    var lateral = new Vector2(-tangente.y, tangente.x);
                    float hauteur = profil.chemin.Interpole(profil.hauteurs, s);
                    float decalage = AplatirKit(bp.z, profil.ha(s), profil.q(s), zone, copie, copies);
                    // Dans un virage plus serré que la largeur de la route, le côté intérieur se replierait sur lui-même (des
                    // triangles à l'envers) : il est ramené à 85 % du rayon du virage (le trottoir s'y amincit).
                    float virage = Vector2.SignedAngle(profil.chemin.Tangente(s - 1.5f), profil.chemin.Tangente(s + 1.5f)) * Mathf.Deg2Rad / 3f;
                    if (s > 3f && s < longueur - 3f && virage * decalage > 0f) decalage = Mathf.Sign(decalage) * Mathf.Min(Mathf.Abs(decalage), 0.85f / Mathf.Abs(virage));
                    Vector2 xz = centre + lateral * decalage;
                    donnees.p.Add(new Vector3(xz.x, hauteur + bp.y - (SurfaceModeleKit - SurfaceSurSolKit), xz.y));
                    var n = new Vector3(tangente.x, 0f, tangente.y) * bn.x + Vector3.up * bn.y + new Vector3(lateral.x, 0f, lateral.y) * bn.z;
                    donnees.n.Add(n.sqrMagnitude > 1e-8f ? n.normalized : Vector3.up);
                    donnees.uv.Add(tourne ? new Vector2(1f - modele.uv[i].x, 1f - modele.uv[i].y) : modele.uv[i]);
                    return index[cle] = donnees.p.Count - 1;
                }
                foreach (var t in modele.tris)
                {
                    // Les faces collées au bout du modèle (le talus de terre) ne servent qu'aux deux bouts du ruban.
                    if ((t.cap < 0 && m > 0) || (t.cap > 0 && m < modules - 1)) continue;
                    int sousBase = Mathf.Min(t.sous, modele.sousMaillages - 1);
                    string fleche = null;
                    bool tourne = false;
                    if (t.sous == 0)
                    {
                        if (m == 0 && profil.flecheDebut != null) fleche = profil.flecheDebut;
                        else if (m == modules - 1 && modules > 1 && profil.flecheFin != null) { fleche = profil.flecheFin; tourne = true; }
                    }
                    int nombre = t.zoneZ == 1 ? copies : 1;
                    for (int copie = 0; copie < nombre; copie++)
                    {
                        // Sur une route large, chaque voie est une copie de la chaussée du modèle : la flèche de virage à gauche
                        // va sur la voie la plus proche de l'axe, celle de virage à droite sur la voie du trottoir.
                        int sous = sousBase;
                        // Sur une route large (3 copies de chaussée ou plus par sens), un tiret blanc sépare les deux voies, au milieu.
                        bool separee = t.sous == 0 && copies >= 3 && copie == copies / 2 && profil.surface == "Plein";
                        if (separee) sous = SousMaillageDe("Plein_Voie");
                        if (fleche != null)
                        {
                            string voulue = copies == 1 ? fleche
                                : copie == 0 && fleche.Contains("L") ? "L"
                                : copie == copies - 1 && fleche.Contains("R") ? "R" : null;
                            if (voulue != null) sous = SousMaillageDe(profil.surface + "_" + voulue + (separee && voulue == "R" ? "V" : ""));
                        }
                        var liste = donnees.tris[sous];
                        liste.Add(Sommet(t.a, t.zoneZ, copie, tourne));
                        liste.Add(Sommet(t.b, t.zoneZ, copie, tourne));
                        liste.Add(Sommet(t.c, t.zoneZ, copie, tourne));
                    }
                }
            }
            // Seuls les sous-maillages utilisés sont gardés.
            var tris = new List<int>[modele.sousMaillages + supplements.Count];
            for (int i = 0; i < tris.Length; i++) tris[i] = donnees.tris[i];
            donnees.tris = tris;
            donnees.supplements.AddRange(supplements);
            return donnees;
        }

        // Le mesh d'une jonction : le modèle déformé par AplatirKit dans les deux directions, tourné et posé au nœud.
        // Calcul pur.
        static DonneesRubanKit ConstruireJonctionKit(BaseKit modele, NoeudKit noeud)
        {
            var donnees = new DonneesRubanKit { tris = new List<int>[modele.sousMaillages] };
            for (int i = 0; i < donnees.tris.Length; i++) donnees.tris[i] = new List<int>();
            float lacet = noeud.lacet * Mathf.Deg2Rad, c = Mathf.Cos(lacet), s = Mathf.Sin(lacet);
            int copiesX = CopiesChausseeKit(noeud.haX), copiesZ = CopiesChausseeKit(noeud.haZ);
            var index = new Dictionary<(int, int, int, int, int), int>();
            // Le repère local de la tuile, dans la scène : x → (cos, -sin), z → (sin, cos) (comme Quaternion.Euler(0, lacet, 0)).
            int Sommet(int i, int zoneX, int copieX, int zoneZ, int copieZ)
            {
                var cle = (i, zoneX, copieX, zoneZ, copieZ);
                if (index.TryGetValue(cle, out int deja)) return deja;
                Vector3 bp = modele.p[i], bn = modele.n[i];
                float lx = AplatirKit(bp.x, noeud.haX, noeud.qX, zoneX, copieX, copiesX), lz = AplatirKit(bp.z, noeud.haZ, noeud.qZ, zoneZ, copieZ, copiesZ);
                donnees.p.Add(new Vector3(noeud.position.x + lx * c + lz * s, noeud.hauteur + bp.y - (SurfaceModeleKit - SurfaceSurSolKit),
                    noeud.position.y - lx * s + lz * c));
                donnees.n.Add(new Vector3(bn.x * c + bn.z * s, bn.y, -bn.x * s + bn.z * c));
                donnees.uv.Add(modele.uv[i]);
                return index[cle] = donnees.p.Count - 1;
            }
            foreach (var t in modele.tris)
            {
                var liste = donnees.tris[Mathf.Min(t.sous, donnees.tris.Length - 1)];
                int nx = t.zoneX == 1 ? copiesX : 1, nz = t.zoneZ == 1 ? copiesZ : 1;
                for (int cx = 0; cx < nx; cx++)
                    for (int cz = 0; cz < nz; cz++)
                    {
                        liste.Add(Sommet(t.a, t.zoneX, cx, t.zoneZ, cz));
                        liste.Add(Sommet(t.b, t.zoneX, cx, t.zoneZ, cz));
                        liste.Add(Sommet(t.c, t.zoneX, cx, t.zoneZ, cz));
                    }
            }
            return donnees;
        }

        // Les rectangles posés sous un ruban (un tous les 2 m) : le terrain y sera aplani.
        static List<SurfaceKit> SurfacesDeProfilKit(ProfilKit profil)
        {
            var surfaces = new List<SurfaceKit>();
            float total = profil.chemin.Total;
            for (float s = 0f; s < total - 0.05f; s += 2f)
            {
                float fin = Mathf.Min(total, s + 2f), milieu = (s + fin) / 2f;
                Vector2 a = profil.chemin.Au(s), b = profil.chemin.Au(fin), corde = b - a;
                if (corde.magnitude < 0.05f) continue;
                surfaces.Add(new SurfaceKit
                {
                    centre = (a + b) / 2f, axe = corde.normalized, demiU = corde.magnitude / 2f + 0.3f,
                    demiV = profil.ha(milieu) + 0.3f + 1.2f * profil.q(milieu),
                    hauteurA = profil.chemin.Interpole(profil.hauteurs, s) + SurfaceSurSolKit,
                    hauteurB = profil.chemin.Interpole(profil.hauteurs, fin) + SurfaceSurSolKit,
                });
            }
            return surfaces;
        }

        // Le mesh d'un ruban ou d'une jonction, enregistré dans Genere/Carte/Routes (refait à chaque construction).
        static Mesh EnregistrerMeshKit(string nom, DonneesRubanKit donnees)
        {
            CreerDossier(DossierCarte, "Routes");
            string chemin = $"{DossierCarte}/Routes/{nom}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(chemin);
            bool existe = mesh;
            if (!existe) mesh = new Mesh();
            mesh.Clear();
            mesh.name = nom;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(donnees.p);
            mesh.SetNormals(donnees.n);
            mesh.SetUVs(0, donnees.uv);
            mesh.subMeshCount = donnees.tris.Length;
            for (int i = 0; i < donnees.tris.Length; i++) mesh.SetTriangles(donnees.tris[i], i);
            mesh.RecalculateBounds();
            if (existe) EditorUtility.SetDirty(mesh);
            else AssetDatabase.CreateAsset(mesh, chemin);
            return mesh;
        }
    }
}

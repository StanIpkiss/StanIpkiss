using UnityEngine;

namespace Ranch
{
    // LE CERVEAU DU TROUPEAU (2026-12-19, Benjamin, les bêtes coincées contre la clôture : « il n'y a pas de cerveau… il faut faire comme une sorte
    // d'entonnoir ») : un plan du terrain autour des bêtes choisies (cases de 75 cm), où chaque case sait par où aller vers le but (la
    // barrière, puis la rampe) sans traverser une clôture, un bac ou un véhicule. D'où qu'elle parte, même d'un coin, une bête a donc
    // toujours un chemin. Passer contre un obstacle, à travers les autres bêtes ou sous le nez du cavalier coûte plus cher : elles restent au
    // large des clôtures et le contournent. Le plan se refait sans arrêt, un petit morceau par image (pas d'à-coup).
    public static class CheminTroupeau
    {
        const int N = 96;               // 72 m de côté
        const float Case = 0.75f;
        const int CasesParImage = 700, PasParImage = 1500;
        const float CoutBloque = 150f, RayonBete = 0.45f, RayonCavalier = 5f;

        // Le plan en service, et celui qu'on prépare.
        static float[] reste = new float[N * N], resteNeuf = new float[N * N];
        static bool[] bloque = new bool[N * N], bloqueNeuf = new bool[N * N];
        // Vrai : le chemin de cette case traverse un obstacle (la barrière est fermée, ou bouchée).
        static bool[] traverse = new bool[N * N], traverseNeuf = new bool[N * N];
        static readonly float[] cout = new float[N * N];
        static Vector3 origine, origineNeuve, but, butNeuf;
        static bool pret;
        static int phase, curseur;      // phase : 0 rien, 1 les obstacles, 2 les distances

        // La file de priorité (tas binaire).
        static float[] tasCle = new float[4096];
        static int[] tasCase = new int[4096];
        static int tasNombre;
        static readonly Collider[] touches = new Collider[24];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Oublier()
        {
            pret = false;
            phase = 0;
        }

        // Une image de calcul : le chemin vers « versBut », le plan centré entre lui et les bêtes.
        public static void Avancer(Vector3 betes, Vector3 versBut, Vector3 cavalier)
        {
            if (phase != 0 && Plat(butNeuf - versBut) > 1.5f) phase = 0;   // le but a changé
            if (phase == 0)
            {
                butNeuf = versBut;
                origineNeuve = (betes + versBut) * 0.5f - new Vector3(N * Case * 0.5f, 0f, N * Case * 0.5f);
                origineNeuve.y = betes.y;
                curseur = 0;
                phase = 1;
            }
            if (phase == 1)
            {
                int fin = Mathf.Min(N * N, curseur + CasesParImage);
                for (; curseur < fin; curseur++) bloqueNeuf[curseur] = Occupee(Centre(curseur, origineNeuve));
                if (curseur < N * N) return;
                Couts(cavalier);
                for (int i = 0; i < resteNeuf.Length; i++) resteNeuf[i] = float.MaxValue;
                tasNombre = 0;
                int depart = Index(butNeuf, origineNeuve);
                if (depart < 0) { phase = 0; pret = false; return; }
                System.Array.Clear(traverseNeuf, 0, traverseNeuf.Length);
                resteNeuf[depart] = 0f;
                Mettre(0f, depart);
                phase = 2;
                return;
            }
            for (int n = 0; n < PasParImage && tasNombre > 0; n++) Etendre();
            if (tasNombre > 0) return;
            (reste, resteNeuf) = (resteNeuf, reste);
            (bloque, bloqueNeuf) = (bloqueNeuf, bloque);
            (traverse, traverseNeuf) = (traverseNeuf, traverse);
            origine = origineNeuve;
            but = butNeuf;
            pret = true;
            phase = 0;
        }

        // Le plan mène-t-il bien à ce but ?
        public static bool Pret(Vector3 versBut) => pret && Plat(but - versBut) < 1.5f;

        // Ce qu'il lui reste à marcher (m, plus cher le long des obstacles) ; un grand nombre hors du plan.
        public static float Reste(Vector3 p)
        {
            int i = pret ? Index(p, origine) : -1;
            return i < 0 ? 999f : Mathf.Min(reste[i], 999f);
        }

        // Aucun chemin libre d'ici au but.
        public static bool Bouche(Vector3 p)
        {
            int i = pret ? Index(p, origine) : -1;
            return i >= 0 && traverse[i];
        }

        // Cette place est-elle libre, là, maintenant ?
        public static bool Libre(Vector3 p) => !Occupee(p);

        // Pour le journal : ce qui bouche le chemin.
        public static string Bouchon(Vector3 p)
        {
            int i = pret ? Index(p, origine) : -1;
            if (i < 0) return "hors du plan";
            bool sortie = !bloque[i];
            for (int pas = 0; pas < 300; pas++)
            {
                int x = i % N, z = i / N, meilleure = -1;
                float mieux = reste[i];
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, nz = z + dz;
                        if (nx < 0 || nz < 0 || nx >= N || nz >= N || reste[nz * N + nx] >= mieux) continue;
                        meilleure = nz * N + nx;
                        mieux = reste[meilleure];
                    }
                if (meilleure < 0) break;
                i = meilleure;
                if (!bloque[i]) { sortie = true; continue; }
                if (!sortie) continue;
                Vector3 c = Centre(i, origine);
                return $"{(Occupee(c) ? dernierObstacle : "rien maintenant")} en ({c.x:0.0}, {c.z:0.0})";
            }
            return "rien";
        }
        static string dernierObstacle = "";

        // Par où aller depuis « p » : elle vise le point du chemin le plus loin (4,5 m) qu'elle atteint tout droit, sans rien toucher.
        public static bool Direction(Vector3 p, out Vector3 direction)
        {
            direction = Vector3.zero;
            int ici = pret ? Index(p, origine) : -1;
            if (ici < 0) return false;
            int suite = ici;
            Vector3 vise = p;
            for (int pas = 0; pas < 6; pas++)
            {
                int meilleure = -1;
                float mieux = reste[suite];
                int x = suite % N, z = suite / N;
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, nz = z + dz;
                        if (nx < 0 || nz < 0 || nx >= N || nz >= N) continue;
                        int j = nz * N + nx;
                        if (reste[j] < mieux) { mieux = reste[j]; meilleure = j; }
                    }
                if (meilleure < 0) break;
                suite = meilleure;
                Vector3 c = Centre(suite, origine);
                if (pas > 0 && !Degage(p, c)) break;
                vise = c;
            }
            direction = vise - p;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.01f) return false;
            direction.Normalize();
            return true;
        }

        static bool Degage(Vector3 de, Vector3 a)
        {
            float d = Plat(a - de);
            int n = Mathf.CeilToInt(d / (Case * 0.5f));
            for (int k = 1; k <= n; k++)
            {
                int i = Index(Vector3.Lerp(de, a, k / (float)n), origine);
                // (tout près d'elle, une case bloquée est celle de la clôture qu'elle frôle : elle s'en écarte)
                if (i < 0 || (bloque[i] && k / (float)n * d > Case)) return false;
            }
            return true;
        }

        // Une bête tiendrait-elle là ? Le sol, les bêtes et les gens ne comptent pas (ils bougent).
        static bool Occupee(Vector3 p)
        {
            p.y = TerrainJeu.Sol(p, p.y);
            // (à partir de 35 cm du sol : 50 avant le 2026-12-19, un abreuvoir de 60 cm se voyait à peine et le chemin le frôlait)
            int n = Physics.OverlapCapsuleNonAlloc(p + Vector3.up * 0.8f, p + Vector3.up * 1.2f, RayonBete, touches, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = touches[i];
                if (c is TerrainCollider || c.CompareTag("Player")) continue;
                if (c.GetComponentInParent<Animal>() || c.GetComponentInParent<Joueur>() || c.GetComponentInParent<Employe>()) continue;
                // (un PNJ : il bouge ; un véhicule, lui, a aussi un CharacterController)
                if (c is CharacterController && !c.GetComponentInParent<Vehicule>()) continue;
                dernierObstacle = c.transform.parent ? c.transform.parent.name + "/" + c.name : c.name;
                return true;
            }
            return false;
        }

        // Ce que coûte un mètre dans chaque case.
        static void Couts(Vector3 cavalier)
        {
            for (int i = 0; i < cout.Length; i++) cout[i] = 1f;
            for (int i = 0; i < cout.Length; i++)
                if (bloqueNeuf[i]) Autour(i, 2, 2.5f, false);
            // le cavalier : elles passent au large
            int lui = Index(cavalier, origineNeuve);
            if (lui >= 0) Autour(lui, Mathf.CeilToInt(RayonCavalier / Case), 7f, true);
            // les bêtes qui ne sont pas du groupe
            foreach (var b in Bovin.Toutes)
            {
                if (!b || b.Choisie || b.Transportee) continue;
                // (toute sa longueur)
                for (int k = -1; k <= 1; k++)
                {
                    int i = Index(b.transform.position + b.transform.forward * (k * 1.2f), origineNeuve);
                    if (i >= 0) Autour(i, 2, 2f, true);
                }
            }
            for (int i = 0; i < cout.Length; i++) if (bloqueNeuf[i]) cout[i] = CoutBloque;
        }

        // Plus cher autour d'une case, de moins en moins jusqu'à « rayon » cases. « ajoute » : s'additionne, sinon le plus cher l'emporte.
        static void Autour(int centre, int rayon, float prix, bool ajoute)
        {
            int x = centre % N, z = centre / N;
            for (int dz = -rayon; dz <= rayon; dz++)
                for (int dx = -rayon; dx <= rayon; dx++)
                {
                    int nx = x + dx, nz = z + dz;
                    if (nx < 0 || nz < 0 || nx >= N || nz >= N) continue;
                    float p = prix * (1f - Mathf.Sqrt(dx * dx + dz * dz) / (rayon + 1f));
                    if (p <= 0f) continue;
                    int j = nz * N + nx;
                    cout[j] = ajoute ? cout[j] + p : Mathf.Max(cout[j], 1f + p);
                }
        }

        // La case la plus proche du but, parmi celles qui restent : ses voisines (Dijkstra).
        static void Etendre()
        {
            float cle = tasCle[0];
            int i = tasCase[0];
            Enlever();
            if (cle > resteNeuf[i]) return;
            int x = i % N, z = i / N;
            for (int dz = -1; dz <= 1; dz++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if (dx == 0 && dz == 0) continue;
                    int nx = x + dx, nz = z + dz;
                    if (nx < 0 || nz < 0 || nx >= N || nz >= N) continue;
                    int j = nz * N + nx;
                    float d = cle + (dx != 0 && dz != 0 ? 1.4142f : 1f) * Case * (cout[i] + cout[j]) * 0.5f;
                    if (d >= resteNeuf[j]) continue;
                    resteNeuf[j] = d;
                    traverseNeuf[j] = traverseNeuf[i] || (bloqueNeuf[i] && !bloqueNeuf[j] && !PresDuBut(x, z));
                    Mettre(d, j);
                }
        }

        // (un but collé à un obstacle : en sortir n'est pas traverser)
        static bool PresDuBut(int x, int z)
        {
            int b = Index(butNeuf, origineNeuve);
            return b >= 0 && bloqueNeuf[b] && Mathf.Abs(b % N - x) <= 1 && Mathf.Abs(b / N - z) <= 1;
        }

        static void Mettre(float cle, int valeur)
        {
            if (tasNombre == tasCle.Length)
            {
                System.Array.Resize(ref tasCle, tasNombre * 2);
                System.Array.Resize(ref tasCase, tasNombre * 2);
            }
            int i = tasNombre++;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (tasCle[parent] <= cle) break;
                tasCle[i] = tasCle[parent];
                tasCase[i] = tasCase[parent];
                i = parent;
            }
            tasCle[i] = cle;
            tasCase[i] = valeur;
        }

        static void Enlever()
        {
            tasNombre--;
            if (tasNombre == 0) return;
            float cle = tasCle[tasNombre];
            int valeur = tasCase[tasNombre], i = 0;
            while (true)
            {
                int enfant = 2 * i + 1;
                if (enfant >= tasNombre) break;
                if (enfant + 1 < tasNombre && tasCle[enfant + 1] < tasCle[enfant]) enfant++;
                if (tasCle[enfant] >= cle) break;
                tasCle[i] = tasCle[enfant];
                tasCase[i] = tasCase[enfant];
                i = enfant;
            }
            tasCle[i] = cle;
            tasCase[i] = valeur;
        }

        static Vector3 Centre(int i, Vector3 depart) => depart + new Vector3((i % N + 0.5f) * Case, 0f, (i / N + 0.5f) * Case);

        static int Index(Vector3 p, Vector3 depart)
        {
            int x = Mathf.FloorToInt((p.x - depart.x) / Case), z = Mathf.FloorToInt((p.z - depart.z) / Case);
            return x < 0 || z < 0 || x >= N || z >= N ? -1 : z * N + x;
        }

        static float Plat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}

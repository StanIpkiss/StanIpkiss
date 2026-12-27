using UnityEngine;

namespace Ranch
{
    // OÙ SONT LA TÊTE ET L'ARME DE JOHN QUAND IL TIRE PAR SA FENÊTRE (2026-12-27, Benjamin : « il faudrait que l'arme il sorte la main à la fenêtre comme ça et
    // il tire là où on vise », « il peut pas tirer à l'intérieur de la voiture »). Du calcul seulement, sans scène : TirParLaVitre s'en sert, et le banc
    // (Tools/Test/PoursuiteHill, « vitre ») le vérifie pour tous les regards.
    // Tout est dans le repère du véhicule (x à droite, y en haut, z devant), mesuré sur le modèle du PickUp4x4, le seul qui a une portière à ouvrir.
    // « lacet » : où il regarde par rapport au pick-up (0 : devant ; −90 : par sa fenêtre ; −172 : derrière). « haut » : degrés au-dessus de l'horizon.
    public static class PoseFenetre
    {
        // Ses yeux, assis droit (le siège du prefab + la caméra du joueur).
        public static readonly Vector3 Yeux = new Vector3(-0.3675f, 1.878f, 0.048f);
        // L'ouverture : l'appui en bas, le montant en haut (la vitre penche vers l'intérieur).
        public const float AppuiX = -0.759f, AppuiY = 1.518f, HautX = -0.624f, HautY = 1.932f, FenetreArriere = -0.051f, FenetreAvantBas = 0.779f, FenetreAvantHaut = 0.583f;
        // Au-delà, à droite, sa propre cabine est devant l'arme ; derrière, c'est sa benne et sa remorque.
        public const float ADroite = 40f, Derriere = -172f;

        struct Cle
        {
            public float lacet, buste;   // buste : de combien il se tourne (degrés)
            public Vector3 tete, arme;   // ses yeux ; la crosse
            public Cle(float l, float b, Vector3 t, Vector3 a) { lacet = l; buste = b; tete = t; arme = a; }
        }

        // De la droite à l'arrière. Devant : l'arme passe au-dessus du rétroviseur. Derrière : la tête sort par la fenêtre, il voit le long de sa remorque.
        static readonly Cle[] Cles =
        {
            new Cle(40f, 30f, new Vector3(-0.43f, 1.850f, 0.210f), new Vector3(-0.810f, 1.840f, 0.680f)),
            new Cle(0f, 25f, new Vector3(-0.45f, 1.840f, 0.210f), new Vector3(-0.820f, 1.830f, 0.660f)),
            new Cle(-45f, 5f, new Vector3(-0.47f, 1.835f, 0.190f), new Vector3(-0.980f, 1.740f, 0.400f)),
            new Cle(-90f, -20f, new Vector3(-0.54f, 1.830f, 0.190f), new Vector3(-1.020f, 1.700f, 0.170f)),
            new Cle(-135f, -55f, new Vector3(-0.83f, 1.780f, 0.330f), new Vector3(-1.130f, 1.660f, 0.030f)),
            new Cle(-172f, -80f, new Vector3(-0.93f, 1.780f, 0.350f), new Vector3(-1.070f, 1.650f, -0.050f)),
        };

        // Le regard le plus proche où il peut tenir l'arme. Très à droite : il se retourne par la gauche.
        public static float Borner(float lacet)
        {
            lacet = Mathf.Repeat(lacet + 180f, 360f) - 180f;
            return lacet > 115f ? Derriere : Mathf.Clamp(lacet, Derriere, ADroite);
        }

        // LE REGARD S'ARRÊTE AU BOUT (Benjamin : « quand je fais une rotation comme ça […] faut que ça bloque à un moment ») : il ne fait pas le tour par derrière.
        // « avant » : où il regardait (sans repasser par 180 : −250 est à sa droite, atteint par la gauche) ; « marge » : ce qu'il dépasse encore en sortant l'arme.
        public static float Depart(float regard) => regard > 115f ? regard - 360f : regard;
        public static float Depasse(float suivi) => Mathf.Max(0f, Mathf.Max(Derriere - suivi, suivi - ADroite));
        public static float Retenir(float avant, float regard, float marge) => Mathf.Clamp(avant + Mathf.DeltaAngle(avant, regard), Derriere - marge, ADroite + marge);

        public static void Lire(float lacet, float haut, out Vector3 tete, out Vector3 arme, out float buste)
        {
            lacet = Borner(lacet);
            int i = 0;
            while (i < Cles.Length - 2 && lacet < Cles[i + 1].lacet) i++;
            Cle a = Cles[i], b = Cles[i + 1];
            float k = Mathf.Clamp01((a.lacet - lacet) / (a.lacet - b.lacet));
            tete = a.tete + (b.tete - a.tete) * k;
            arme = a.arme + (b.arme - a.arme) * k;
            buste = a.buste + (b.buste - a.buste) * k;
            // il lève ou baisse le bras avec le regard, sans rentrer dans la portière
            arme.y = Mathf.Max(AppuiY + 0.1f, arme.y + Mathf.Clamp(Mathf.Sin(haut * Mathf.Deg2Rad) * 0.35f, -0.12f, 0.16f));
        }

        // La carrosserie, en quatre boîtes : la caisse, le bas et le haut de la cabine (le pare-brise penche), le toit exclu du reste.
        static readonly Vector3[] Bas = { new Vector3(-0.95f, 0.2f, -2.3f), new Vector3(-0.74f, 1.5f, -0.28f), new Vector3(-0.7f, 1.72f, -0.28f) };
        static readonly Vector3[] Haut = { new Vector3(0.95f, 1.54f, 2.3f), new Vector3(0.74f, 1.72f, 1.08f), new Vector3(0.7f, 2.16f, 0.88f) };

        // La balle, du canon à sa cible, passe-t-elle à côté de son propre pick-up ?
        public static bool Libre(Vector3 canon, Vector3 cible)
        {
            for (int i = 0; i < Bas.Length; i++) if (Traverse(canon, cible, Bas[i], Haut[i])) return false;
            return true;
        }

        static bool Traverse(Vector3 a, Vector3 b, Vector3 bas, Vector3 haut)
        {
            float entre = 0f, sort = 1f;
            return Tranche(a.x, b.x, bas.x, haut.x, ref entre, ref sort) && Tranche(a.y, b.y, bas.y, haut.y, ref entre, ref sort) && Tranche(a.z, b.z, bas.z, haut.z, ref entre, ref sort);
        }

        static bool Tranche(float a, float b, float bas, float haut, ref float entre, ref float sort)
        {
            float d = b - a;
            if (Mathf.Abs(d) < 1e-6f) return a > bas && a < haut;
            float t1 = (bas - a) / d, t2 = (haut - a) / d;
            entre = Mathf.Max(entre, Mathf.Min(t1, t2));
            sort = Mathf.Min(sort, Mathf.Max(t1, t2));
            return entre < sort;
        }
    }
}
